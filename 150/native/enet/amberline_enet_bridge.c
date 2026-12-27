#include <stddef.h>
#include <stdlib.h>
#include <string.h>

#define AMBERLINE_ENET_BRIDGE_BUILD 1
#include "amberline_enet_bridge.h"
#include "enet/enet.h"
#include "enet/time.h"
#include "enet/utility.h"

#if defined(_MSC_VER)
__declspec(thread) static char amberline_enet_error[256];
#else
static _Thread_local char amberline_enet_error[256];
#endif

static void
amberline_enet_set_error (const char * message)
{
    if (message == NULL)
      message = "native ENet error";

    strncpy (amberline_enet_error, message, sizeof (amberline_enet_error) - 1);
    amberline_enet_error [sizeof (amberline_enet_error) - 1] = '\0';
}

const char *
amberline_enet_last_error (void)
{
    return amberline_enet_error;
}

int
amberline_enet_initialize (void)
{
    int result = enet_initialize ();
    if (result < 0)
      amberline_enet_set_error ("enet_initialize failed");
    return result;
}

void
amberline_enet_deinitialize (void)
{
    enet_deinitialize ();
}

uint32_t
amberline_enet_linked_version (void)
{
    return (uint32_t) enet_linked_version ();
}

/* NOT STOCK ENET (1.0.0.150, 27 December 2026): a client that loses packets is sent its game packets twice.
   A lost reliable packet holds back everything behind it on its channel until ENet sends it again, a round trip and four variances
   later (twice that when the second one is lost too), and a lost route or replication block is never sent again. So while a client
   loses packets, each datagram's game commands leave once more, AMBERLINE_ECHO_DELAY ms later, in a datagram of their own.
   The client keeps one of the two: ENet drops a reliable sequence number it already has and an unsequenced group already in its
   window, and the 1.0.0.150 client does the same (its handlers for commands 6 and 9: 0x7b1440 with 0x7ad390, and 0x7b1310).
   - Acknowledgements are left out: the client would measure its round trip on them, too long by the delay.
   - Fragments are left out: the client stops reading a datagram at a fragment of the packet it has just finished.
   - The second datagram carries the time it leaves at, so this side's round trip stays right.
   On: a 5 s window in which at least 3 in 100 reliable commands had to be sent again. Off: 60 s below 1 in 200.
   AMBERLINE_ENET_ECHO=0 in the environment turns it off, =2 keeps it on for every client. */
enum
{
    AMBERLINE_ECHO_DELAY = 20,
    AMBERLINE_ECHO_SLOTS = 16,
    AMBERLINE_ECHO_WINDOW = 5000,
    AMBERLINE_ECHO_HOLD = 60000,
    AMBERLINE_ECHO_LEAST = 30
};

typedef struct AmberlineEcho
{
    enet_uint32 due;
    size_t length;
    enet_uint8 data [AMBERLINE_ENET_MAXIMUM_MTU];
} AmberlineEcho;

typedef struct AmberlineEchoPeer
{
    enet_uint32 connect_id;
    enet_uint32 window_start;
    enet_uint32 window_reliable;
    enet_uint32 window_resent;
    enet_uint32 last_lost;
    enet_uint32 lossy_at;
    enet_uint32 sent;
    int on;
    size_t first;
    size_t count;
    AmberlineEcho slots [AMBERLINE_ECHO_SLOTS];
} AmberlineEchoPeer;

static int
amberline_enet_echo_mode (void)
{
    const char * mode = getenv ("AMBERLINE_ENET_ECHO");
    if (mode != NULL && strcmp (mode, "0") == 0)
      return 0;
    return mode != NULL && strcmp (mode, "2") == 0 ? 2 : 1;
}

/* Counts what was sent and sent again, and decides whether this client gets its packets twice. */
static void
amberline_enet_echo_measure (AmberlineEchoPeer * echo, const ENetPeer * peer, enet_uint32 reliable, enet_uint32 now)
{
    /* ENet clears packetsLost about every 10 s. */
    echo -> window_resent += peer -> packetsLost >= echo -> last_lost ? peer -> packetsLost - echo -> last_lost : peer -> packetsLost;
    echo -> last_lost = peer -> packetsLost;
    echo -> window_reliable += reliable;
    if (ENET_TIME_DIFFERENCE (now, echo -> window_start) < AMBERLINE_ECHO_WINDOW)
      return;

    if (echo -> window_reliable >= AMBERLINE_ECHO_LEAST)
    {
        if (echo -> window_resent * 100 >= echo -> window_reliable * 3)
        {
            echo -> on = 1;
            echo -> lossy_at = now;
        }
        else
        if (echo -> window_resent * 200 >= echo -> window_reliable)
          echo -> lossy_at = now;
    }
    if (echo -> on && ENET_TIME_DIFFERENCE (now, echo -> lossy_at) >= AMBERLINE_ECHO_HOLD)
      echo -> on = 0;
    echo -> window_start = now;
    echo -> window_reliable = 0;
    echo -> window_resent = 0;
}

/* After each datagram (protocol.c, enet_protocol_send_outgoing_commands). */
static void ENET_CALLBACK
amberline_enet_echo_keep (ENetHost * host, ENetPeer * peer)
{
    AmberlineEchoPeer * echo = (AmberlineEchoPeer *) peer -> data;
    AmberlineEcho * slot;
    ENetProtocolHeader header;
    enet_uint32 reliable = 0;
    size_t index, length = sizeof (ENetProtocolHeader);

    if (peer -> state != ENET_PEER_STATE_CONNECTED)
      return;
    if (echo == NULL)
    {
        echo = (AmberlineEchoPeer *) calloc (1, sizeof (AmberlineEchoPeer));
        if (echo == NULL)
          return;
        peer -> data = echo;
    }
    if (echo -> connect_id != peer -> connectID || echo -> window_start == 0)
    {
        memset (echo, 0, offsetof (AmberlineEchoPeer, slots));
        echo -> connect_id = peer -> connectID;
        echo -> window_start = ENET_MAX (host -> serviceTime, 1);
        echo -> last_lost = peer -> packetsLost;
    }

    for (index = 0; index < host -> commandCount; ++ index)
      if (host -> commands [index].header.command & ENET_PROTOCOL_COMMAND_FLAG_ACKNOWLEDGE)
        ++ reliable;
    amberline_enet_echo_measure (echo, peer, reliable, host -> serviceTime);
    if (! echo -> on && amberline_enet_echo_mode () != 2)
      return;
    if (echo -> count == AMBERLINE_ECHO_SLOTS)
      return;

    slot = & echo -> slots [(echo -> first + echo -> count) % AMBERLINE_ECHO_SLOTS];
    for (index = 1; index + 1 < host -> bufferCount; ++ index)
    {
        const ENetProtocol * command = (const ENetProtocol *) host -> buffers [index].data;
        const ENetBuffer * payload = & host -> buffers [index + 1];
        enet_uint8 number = command -> header.command & ENET_PROTOCOL_COMMAND_MASK;

        /* A command without a payload is alone in its buffer; the other kinds that have one are skipped with it. */
        if (number != ENET_PROTOCOL_COMMAND_SEND_RELIABLE && number != ENET_PROTOCOL_COMMAND_SEND_UNSEQUENCED)
        {
            if (number == ENET_PROTOCOL_COMMAND_SEND_UNRELIABLE || number == ENET_PROTOCOL_COMMAND_SEND_FRAGMENT ||
                number == ENET_PROTOCOL_COMMAND_SEND_UNRELIABLE_FRAGMENT)
              ++ index;
            continue;
        }
        if (length + host -> buffers [index].dataLength + payload -> dataLength > sizeof (slot -> data))
          return;
        memcpy (slot -> data + length, host -> buffers [index].data, host -> buffers [index].dataLength);
        length += host -> buffers [index].dataLength;
        memcpy (slot -> data + length, payload -> data, payload -> dataLength);
        length += payload -> dataLength;
        ++ index;
    }
    if (length == sizeof (ENetProtocolHeader))
      return;

    memcpy (& header, host -> buffers [0].data, offsetof (ENetProtocolHeader, sentTime));
    header.peerID |= ENET_HOST_TO_NET_16 (ENET_PROTOCOL_HEADER_FLAG_SENT_TIME);
    header.sentTime = 0;
    memcpy (slot -> data, & header, sizeof (header));
    slot -> length = length;
    slot -> due = host -> serviceTime + AMBERLINE_ECHO_DELAY;
    ++ echo -> count;
}

/* Sends every second datagram that is due. Returns the time until the next one, or `wait` when that comes first. */
static enet_uint32
amberline_enet_echo_send (ENetHost * host, enet_uint32 wait)
{
    ENetPeer * peer;
    enet_uint32 now;

    if (host -> sentCallback == NULL)
      return wait;
    now = enet_time_get ();
    for (peer = host -> peers; peer < & host -> peers [host -> peerCount]; ++ peer)
    {
        AmberlineEchoPeer * echo = (AmberlineEchoPeer *) peer -> data;
        if (echo == NULL)
          continue;
        if (peer -> state != ENET_PEER_STATE_CONNECTED || echo -> connect_id != peer -> connectID)
          echo -> count = 0;
        while (echo -> count > 0)
        {
            AmberlineEcho * slot = & echo -> slots [echo -> first];
            enet_uint16 sent_time = ENET_HOST_TO_NET_16 (now & 0xFFFF);
            ENetBuffer buffer;

            if (ENET_TIME_LESS (now, slot -> due))
            {
                wait = ENET_MIN (wait, ENET_TIME_DIFFERENCE (slot -> due, now));
                break;
            }
            memcpy (slot -> data + offsetof (ENetProtocolHeader, sentTime), & sent_time, sizeof (sent_time));
            buffer.data = slot -> data;
            buffer.dataLength = slot -> length;
            /* A second copy that cannot leave is not missed: the first one follows ENet's own rules. */
            if (enet_socket_send (host -> socket, & peer -> address, & buffer, 1) > 0)
              ++ echo -> sent;
            echo -> first = (echo -> first + 1) % AMBERLINE_ECHO_SLOTS;
            -- echo -> count;
        }
    }
    return wait;
}

uint32_t
amberline_enet_peer_echoes (const LeagueEnetPeer * opaque_peer)
{
    const ENetPeer * peer = (const ENetPeer *) opaque_peer;
    const AmberlineEchoPeer * echo = peer == NULL ? NULL : (const AmberlineEchoPeer *) peer -> data;
    return echo == NULL || echo -> connect_id != peer -> connectID ? 0 : echo -> sent;
}

static LeagueEnetHost *
amberline_enet_host_create_with_limits (const char * bind_host,
                                     uint16_t port,
                                     size_t peer_limit,
                                     size_t channel_limit,
                                     uint32_t incoming_bandwidth,
                                     uint32_t outgoing_bandwidth,
                                     int enable_crc32,
                                     size_t maximum_packet_size,
                                     size_t maximum_waiting_data)
{
    ENetAddress address;
    ENetHost * host;

    memset (& address, 0, sizeof (address));
    address.host = ENET_HOST_ANY;
    address.port = port;

    if (bind_host != NULL && bind_host [0] != '\0' &&
        enet_address_set_host (& address, bind_host) < 0)
    {
        amberline_enet_set_error ("could not resolve bind host");
        return NULL;
    }

    host = enet_host_create (& address,
                             peer_limit,
                             channel_limit,
                             incoming_bandwidth,
                             outgoing_bandwidth);
    if (host == NULL)
    {
        amberline_enet_set_error ("enet_host_create failed");
        return NULL;
    }

    /* Every peer of the host, incoming (protocol.c, connect) or outgoing (host.c), starts at host -> mtu and only lowers it. */
    host -> mtu = AMBERLINE_ENET_MAXIMUM_MTU;

    if (maximum_packet_size != 0)
      host -> maximumPacketSize = maximum_packet_size;
    if (maximum_waiting_data != 0)
    {
      host -> maximumWaitingData = maximum_waiting_data;
      host -> enforceWaitingDataLimit = 1;
    }

    /* Keep the legacy optional checksum property behind the bridge instead of
       changing ENet's wire code. */
    host -> checksum = enable_crc32 ? enet_crc32 : NULL;
    /* A second datagram has no checksum of its own, and the game's hosts use none. */
    host -> sentCallback = enable_crc32 || amberline_enet_echo_mode () == 0 ? NULL : amberline_enet_echo_keep;
    return (LeagueEnetHost *) host;
}

/* Preserve this seven-argument export for generic and older consumers. */
LeagueEnetHost *
amberline_enet_host_create (const char * bind_host,
                         uint16_t port,
                         size_t peer_limit,
                         size_t channel_limit,
                         uint32_t incoming_bandwidth,
                         uint32_t outgoing_bandwidth,
                         int enable_crc32)
{
    return amberline_enet_host_create_with_limits(bind_host, port, peer_limit,
        channel_limit, incoming_bandwidth, outgoing_bandwidth, enable_crc32, 0, 0);
}

/* A separate symbol is an explicit capability check for bounded hosts. */
LeagueEnetHost *
amberline_enet_host_create_bounded (const char * bind_host,
                                 uint16_t port,
                                 size_t peer_limit,
                                 size_t channel_limit,
                                 uint32_t incoming_bandwidth,
                                 uint32_t outgoing_bandwidth,
                                 int enable_crc32,
                                 size_t maximum_packet_size,
                                 size_t maximum_waiting_data)
{
    return amberline_enet_host_create_with_limits(bind_host, port, peer_limit,
        channel_limit, incoming_bandwidth, outgoing_bandwidth, enable_crc32,
        maximum_packet_size, maximum_waiting_data);
}

void
amberline_enet_host_destroy (LeagueEnetHost * opaque_host)
{
    ENetHost * host = (ENetHost *) opaque_host;
    size_t index;

    if (host == NULL)
      return;
    host -> sentCallback = NULL;
    for (index = 0; index < host -> peerCount; ++ index)
    {
        free (host -> peers [index].data);
        host -> peers [index].data = NULL;
    }
    enet_host_destroy (host);
}

uint16_t
amberline_enet_host_port (const LeagueEnetHost * opaque_host)
{
    if (opaque_host == NULL)
      return 0;
    return ((const ENetHost *) opaque_host) -> address.port;
}

int
amberline_enet_host_connect (LeagueEnetHost * opaque_host,
                          const char * remote_host,
                          uint16_t port,
                          size_t channel_count,
                          uint32_t data,
                          LeagueEnetPeer ** peer_out)
{
    ENetAddress address;
    ENetPeer * peer;

    if (peer_out != NULL)
      * peer_out = NULL;

    if (opaque_host == NULL || remote_host == NULL || peer_out == NULL)
    {
        amberline_enet_set_error ("invalid host, remote host, or peer output");
        return -1;
    }

    memset (& address, 0, sizeof (address));
    address.port = port;
    if (enet_address_set_host (& address, remote_host) < 0)
    {
        amberline_enet_set_error ("could not resolve remote host");
        return -1;
    }

    peer = enet_host_connect ((ENetHost *) opaque_host,
                              & address,
                              channel_count,
                              data);
    if (peer == NULL)
    {
        amberline_enet_set_error ("enet_host_connect failed");
        return -1;
    }

    /* ENet owns this object for the lifetime of the host. The ABI handle is
       deliberately just the stable native peer address; no second wrapper is
       allocated and therefore there is nothing for callers to free. */
    * peer_out = (LeagueEnetPeer *) peer;
    return 0;
}

static void
amberline_enet_copy_event (LeagueEnetEvent * destination, const ENetEvent * source)
{
    destination -> type = (int32_t) source -> type;
    destination -> channel = (int32_t) source -> channelID;
    destination -> data = (uint32_t) source -> data;
    destination -> peer = (uintptr_t) source -> peer;
    destination -> packet = (uintptr_t) source -> packet;
}

static void
amberline_enet_clear_event (LeagueEnetEvent * event)
{
    memset (event, 0, sizeof (* event));
    event -> type = AMBERLINE_ENET_EVENT_NONE;
    event -> channel = -1;
}

/* NOT STOCK ENET (1.0.0.150, 21 December 2026): the server never thins out unreliable packets.
   ENet lowers a peer's throttle by 2/32 for every acknowledgement slower than the calm of the last 5 seconds, and drops unreliable
   packets by it. The 150 client's routes (0x5E) and replication (0xC1) are unsequenced, so a ping that rose from 18 to 60 ms
   lost nearly every one of them for 3 to 9 seconds (bench, one client), while the server counted them as delivered. Only this side's own peer is changed: nothing is sent to the client. Without the drops, a game sends
   about 60 small packets a second to a client, far below what the throttle is meant for.
   AMBERLINE_ENET_THROTTLE=1 in the environment keeps ENet's own behaviour. */
static void
amberline_enet_hold_throttle_open (const ENetEvent * event)
{
    const char * keep;

    if (event -> type != ENET_EVENT_TYPE_CONNECT || event -> peer == NULL)
      return;
    keep = getenv ("AMBERLINE_ENET_THROTTLE");
    if (keep != NULL && strcmp (keep, "1") == 0)
      return;
    event -> peer -> packetThrottleDeceleration = 0;
    event -> peer -> packetThrottle = event -> peer -> packetThrottleLimit;
}

int
amberline_enet_host_service (LeagueEnetHost * opaque_host,
                          LeagueEnetEvent * event,
                          uint32_t timeout_ms)
{
    ENetEvent native_event;
    int result;
    enet_uint32 started;

    if (opaque_host == NULL || event == NULL)
    {
        amberline_enet_set_error ("invalid host or event output");
        return -1;
    }

    amberline_enet_clear_event (event);
    memset (& native_event, 0, sizeof (native_event));
    started = enet_time_get ();
    for (;;)
    {
        enet_uint32 elapsed = ENET_TIME_DIFFERENCE (enet_time_get (), started);
        enet_uint32 left = elapsed < timeout_ms ? timeout_ms - elapsed : 0;
        enet_uint32 wait = amberline_enet_echo_send ((ENetHost *) opaque_host, left);
        result = enet_host_service ((ENetHost *) opaque_host, & native_event, wait);
        if (result != 0 || wait >= left)
          break;
    }
    if (result < 0)
    {
        amberline_enet_set_error ("enet_host_service failed");
        return -1;
    }
    if (result > 0)
    {
        amberline_enet_hold_throttle_open (& native_event);
        amberline_enet_copy_event (event, & native_event);
    }
    return result;
}

int
amberline_enet_host_check_events (LeagueEnetHost * opaque_host,
                               LeagueEnetEvent * event)
{
    ENetEvent native_event;
    int result;

    if (opaque_host == NULL || event == NULL)
    {
        amberline_enet_set_error ("invalid host or event output");
        return -1;
    }

    amberline_enet_clear_event (event);
    memset (& native_event, 0, sizeof (native_event));
    result = enet_host_check_events ((ENetHost *) opaque_host, & native_event);
    if (result < 0)
    {
        amberline_enet_set_error ("enet_host_check_events failed");
        return -1;
    }
    if (result > 0)
    {
        amberline_enet_hold_throttle_open (& native_event);
        amberline_enet_copy_event (event, & native_event);
    }
    return result;
}

void
amberline_enet_host_flush (LeagueEnetHost * opaque_host)
{
    if (opaque_host == NULL)
      return;
    enet_host_flush ((ENetHost *) opaque_host);
    amberline_enet_echo_send ((ENetHost *) opaque_host, 0);
}

int
amberline_enet_peer_send (LeagueEnetPeer * opaque_peer,
                       uint8_t channel,
                       const uint8_t * data,
                       size_t length,
                       uint32_t flags)
{
    ENetPacket * packet;
    int result;

    if (opaque_peer == NULL || (data == NULL && length != 0))
    {
        amberline_enet_set_error ("invalid peer or packet data");
        return -1;
    }

    packet = enet_packet_create (data, length, flags);
    if (packet == NULL)
    {
        amberline_enet_set_error ("enet_packet_create failed");
        return -1;
    }

    result = enet_peer_send ((ENetPeer *) opaque_peer, channel, packet);
    if (result < 0)
    {
        enet_packet_destroy (packet);
        amberline_enet_set_error ("enet_peer_send failed");
    }
    return result;
}

void
amberline_enet_peer_disconnect (LeagueEnetPeer * opaque_peer, uint32_t data)
{
    if (opaque_peer != NULL)
      enet_peer_disconnect ((ENetPeer *) opaque_peer, data);
}

void
amberline_enet_peer_disconnect_now (LeagueEnetPeer * opaque_peer, uint32_t data)
{
    if (opaque_peer != NULL)
      enet_peer_disconnect_now ((ENetPeer *) opaque_peer, data);
}

void
amberline_enet_peer_disconnect_later (LeagueEnetPeer * opaque_peer, uint32_t data)
{
    if (opaque_peer != NULL)
      enet_peer_disconnect_later ((ENetPeer *) opaque_peer, data);
}

void
amberline_enet_peer_reset (LeagueEnetPeer * opaque_peer)
{
    if (opaque_peer != NULL)
      enet_peer_reset ((ENetPeer *) opaque_peer);
}

void
amberline_enet_peer_ping (LeagueEnetPeer * opaque_peer)
{
    if (opaque_peer != NULL)
      enet_peer_ping ((ENetPeer *) opaque_peer);
}

int
amberline_enet_peer_stats (const LeagueEnetPeer * opaque_peer,
                        LeagueEnetPeerStats * stats)
{
    const ENetPeer * peer;

    if (opaque_peer == NULL || stats == NULL)
    {
        amberline_enet_set_error ("invalid peer or stats output");
        return -1;
    }

    peer = (const ENetPeer *) opaque_peer;
    memset (stats, 0, sizeof (* stats));
    stats -> state = (uint32_t) peer -> state;
    stats -> channel_count = (uint32_t) peer -> channelCount;
    stats -> round_trip_time_ms = peer -> roundTripTime;
    stats -> round_trip_time_variance_ms = peer -> roundTripTimeVariance;
    stats -> packet_loss = peer -> packetLoss;
    stats -> packet_loss_variance = peer -> packetLossVariance;
    stats -> packets_sent = peer -> packetsSent;
    stats -> packets_lost = peer -> packetsLost;
    stats -> incoming_data_total = peer -> incomingDataTotal;
    stats -> outgoing_data_total = peer -> outgoingDataTotal;
    stats -> waiting_data_bytes = peer -> totalWaitingData;
    stats -> address_host = peer -> address.host;
    stats -> address_port = peer -> address.port;
    stats -> mtu = (uint16_t) peer -> mtu;
    return 0;
}

size_t
amberline_enet_packet_length (uintptr_t opaque_packet)
{
    if (opaque_packet == 0)
      return 0;
    return ((const ENetPacket *) opaque_packet) -> dataLength;
}

uint32_t
amberline_enet_packet_flags (uintptr_t opaque_packet)
{
    if (opaque_packet == 0)
      return 0;
    return ((const ENetPacket *) opaque_packet) -> flags;
}

int
amberline_enet_packet_copy (uintptr_t opaque_packet,
                         uint8_t * destination,
                         size_t destination_length)
{
    const ENetPacket * packet;

    if (opaque_packet == 0)
    {
        amberline_enet_set_error ("invalid packet");
        return -1;
    }

    packet = (const ENetPacket *) opaque_packet;
    if (packet -> dataLength > destination_length ||
        (packet -> dataLength != 0 && destination == NULL))
    {
        amberline_enet_set_error ("packet destination is too small");
        return -1;
    }

    if (packet -> dataLength != 0)
      memcpy (destination, packet -> data, packet -> dataLength);
    return 0;
}

void
amberline_enet_event_dispose (LeagueEnetEvent * event)
{
    if (event == NULL)
      return;

    if (event -> packet != 0)
      enet_packet_destroy ((ENetPacket *) event -> packet);
    event -> packet = 0;
}
