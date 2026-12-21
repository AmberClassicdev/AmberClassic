#!/usr/bin/env python3
"""Decode LoLReplay (.lrf) files of the 1.0.0.150 era into game packets.

Usage: python3 lrf150.py <file.lrf> <out.jsonl.gz>
Needs pycryptodome (pip install pycryptodome).

File layout (LoLReplay 0.7.9 / 0.8.0):
  4 bytes ?, u32 header length, JSON header (clientVersion, clientHash = MD5 of
  "League of Legends.exe", encryptionKey, spectatorMode, dataIndex...).
  Then the "stream" entry of dataIndex: a QuickLZ level 3 block (byte 0 flags:
  bit0 compressed, bit1 4-byte sizes; u32 compressed size; u32 raw size).
  Raw stream = records [u32|float time ms][u32 length][data], separated by 0x0A.

Player recording (spectatorMode false): each record is one raw ENet datagram
  (LoL ENet: 4-byte header, u16 peer (bit15 = sent time follows), commands in
  big endian). Payloads are Blowfish-ECB with the 16-byte key from the header,
  only whole 8-byte blocks encrypted, the tail is plain.
Spectator recording (spectatorMode true): records alternate HTTP request /
  response to /observer-mode/rest/consumer/. Chunks and keyframes are
  Blowfish-ECB (PKCS5) with key = BF(gameId as text).decrypt(b64 header key),
  then gzip. Inside: blocks [marker][time][len][type][param][content]
  (marker 0x80 time u8 delta else float; 0x10 len u8 else u32; 0x40 no type
  byte; 0x20 param signed int8 delta else u32; low nibble = channel).
"""
import base64, gzip, json, struct, sys
from Crypto.Cipher import Blowfish


def qlz3(src):
    flags = src[0]
    if not flags & 2:
        raise ValueError('short QuickLZ header not handled')
    csize, dsize = struct.unpack('<II', src[1:9])
    if not flags & 1:
        return bytes(src[9:9 + dsize])
    s, dst, cw = 9, bytearray(), 1
    while len(dst) < dsize:
        if cw == 1:
            cw = struct.unpack('<I', src[s:s + 4])[0]
            s += 4
        if (cw & 1) and len(dst) <= dsize - 11:
            cw >>= 1
            f = struct.unpack('<I', (src[s:s + 4] + b'\0\0\0\0')[:4])[0]
            if f & 3 == 0:
                off, ml, s = (f & 0xff) >> 2, 3, s + 1
            elif f & 2 == 0:
                off, ml, s = (f & 0xffff) >> 2, 3, s + 2
            elif f & 1 == 0:
                off, ml, s = (f & 0xffff) >> 6, ((f >> 2) & 15) + 3, s + 2
            elif f & 127 != 3:
                off, ml, s = (f >> 7) & 0x1ffff, ((f >> 2) & 0x1f) + 2, s + 3
            else:
                off, ml, s = f >> 15, ((f >> 7) & 255) + 3, s + 4
            st = len(dst) - off
            for i in range(ml):
                dst.append(dst[st + i])
        else:
            dst.append(src[s])
            s += 1
            cw >>= 1
    if s != csize:
        raise ValueError('QuickLZ size mismatch %d != %d' % (s, csize))
    return bytes(dst)


def records(raw, float_time):
    p = 0
    while p < len(raw):
        t, l = struct.unpack('<fI' if float_time else '<II', raw[p:p + 8])
        yield t, raw[p + 8:p + 8 + l]
        p += 8 + l
        if p < len(raw):
            if raw[p] != 0x0A:
                raise ValueError('record separator missing at %d' % p)
            p += 1


# ENet command sizes (header included), LoL 2012 variant.
ENET_SIZE = {1: 8, 2: 44, 3: 40, 4: 8, 5: 4, 6: 6, 7: 8, 8: 24, 9: 8, 10: 12, 11: 16}


def enet_commands(dg):
    peer, = struct.unpack('>H', dg[4:6])
    p = 8 if peer & 0x8000 else 6
    out = []
    while p < len(dg):
        c, ch = dg[p], dg[p + 1]
        n = c & 0x0F
        h = ENET_SIZE[n]
        data = None
        if n == 6:
            l, = struct.unpack('>H', dg[p + 4:p + 6]); data = dg[p + h:p + h + l]; h += l
        elif n in (7, 9):
            l, = struct.unpack('>H', dg[p + 6:p + 8]); data = dg[p + h:p + h + l]; h += l
        elif n == 8:
            ss, l, cnt, num, tot, off = struct.unpack('>HHIIII', dg[p + 4:p + 24])
            data = (ss, tot, off, dg[p + 24:p + 24 + l]); h += l
        out.append((n, ch, data))
        p += h
    if p != len(dg):
        raise ValueError('ENet overrun')
    return out


def player_packets(raw, key):
    bf = Blowfish.new(key, Blowfish.MODE_ECB)
    dec = lambda b: bf.decrypt(b[:len(b) // 8 * 8]) + b[len(b) // 8 * 8:]
    frags = {}
    for t, dg in records(raw, True):
        flag = bool(struct.unpack('>H', dg[4:6])[0] & 0x8000)
        try:
            cmds = enet_commands(dg)
        except Exception:
            yield {'t': t, 'enet_unparsed': dg.hex()}
            continue
        for n, ch, data in cmds:
            if n in (6, 7, 9):
                yield {'t': t, 'ch': ch, 'timeflag': flag, 'enet': n, 'hex': dec(data).hex()}
            elif n == 8:
                ss, tot, off, fd = data
                f = frags.setdefault((ch, ss), {})
                f[off] = fd
                if sum(map(len, f.values())) >= tot:
                    whole = b''.join(f[k] for k in sorted(f))
                    del frags[(ch, ss)]
                    yield {'t': t, 'ch': ch, 'timeflag': flag, 'enet': 8, 'hex': dec(whole).hex()}


def chunk_blocks(c):
    p, t, typ, prm = 0, 0.0, None, 0
    while p < len(c):
        m = c[p]; p += 1
        if m & 0x80: t += c[p] / 1000.0; p += 1
        else: t = struct.unpack('<f', c[p:p + 4])[0]; p += 4
        if m & 0x10: l = c[p]; p += 1
        else: l = struct.unpack('<I', c[p:p + 4])[0]; p += 4
        if not m & 0x40: typ = c[p]; p += 1
        if m & 0x20: prm = (prm + struct.unpack('b', c[p:p + 1])[0]) & 0xFFFFFFFF; p += 1
        else: prm = struct.unpack('<I', c[p:p + 4])[0]; p += 4
        yield t, m & 0x0F, typ, prm, c[p:p + l]
        p += l
    if p != len(c):
        raise ValueError('chunk overrun')


def http_exchanges(raw):
    """(request line, response body) pairs of a spectator recording.

    Two layouts exist: one record per request and one per bare response body
    (LoLReplay 0.7.9), or the response as captured TCP segments, starting with
    the HTTP status line and headers, split over several records (0.8.0).
    """
    req, parts = None, []
    def flush():
        if req is None:
            return None
        resp = b''.join(parts)
        if resp.startswith(b'HTTP/'):
            end = resp.find(b'\r\n\r\n')
            head = resp[:end].decode('latin1').lower()
            resp = resp[end + 4:]
            for line in head.split('\r\n'):
                if line.startswith('content-length:'):
                    resp = resp[:int(line.split(':', 1)[1])]
        return req, resp
    for _, d in records(raw, False):
        if d.startswith(b'GET '):
            x = flush()
            if x:
                yield x
            req, parts = d.split(b'\r\n', 1)[0].decode('latin1'), []
        else:
            parts.append(d)
    x = flush()
    if x:
        yield x


def spectator_packets(raw, b64key, game_id):
    x = Blowfish.new(str(game_id).encode(), Blowfish.MODE_ECB).decrypt(base64.b64decode(b64key))
    key = x[:-x[-1]]
    for req, body in http_exchanges(raw):
        if '/getGameDataChunk/' not in req and '/getKeyFrame/' not in req:
            continue
        src = ('chunk' if 'Chunk' in req else 'keyframe') + req.split()[1].split('/')[-2]
        try:
            y = Blowfish.new(key, Blowfish.MODE_ECB).decrypt(body)
            plain = gzip.decompress(y[:-y[-1]])
        except Exception:
            # Not a chunk (HTTP error page, cut download): keep a trace of it.
            yield {'src': src, 'undecoded': body[:64].hex(), 'len': len(body)}
            continue
        for t, ch, typ, prm, c in chunk_blocks(plain):
            # Full wire packet = opcode, u32 net id, content.
            yield {'src': src, 't': round(t, 3), 'ch': ch, 'op': typ, 'netid': prm,
                   'hex': (bytes([typ]) + struct.pack('<I', prm) + c).hex()}


def main(path, out):
    d = open(path, 'rb').read()
    hl, = struct.unpack('<I', d[4:8])
    head = json.loads(d[8:8 + hl])
    st = next(x['Value'] for x in head['dataIndex'] if x['Key'] == 'stream')
    raw = qlz3(d[8 + hl + st['offset']:8 + hl + st['offset'] + st['size']])
    if head.get('spectatorMode'):
        gid = int(raw.split(b'getGameMetaData/')[1].split(b'/')[1])
        pk = spectator_packets(raw, head['encryptionKey'], gid)
    else:
        pk = player_packets(raw, base64.b64decode(head['encryptionKey']))
    n = 0
    with gzip.open(out, 'wt') as w:
        w.write(json.dumps({'header': {k: v for k, v in head.items() if k != 'players'},
                            'players': head.get('players')}, ensure_ascii=False) + '\n')
        for p in pk:
            w.write(json.dumps(p) + '\n'); n += 1
    print(path, head.get('clientVersion'), 'spectator' if head.get('spectatorMode') else 'player', n, 'packets')


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
