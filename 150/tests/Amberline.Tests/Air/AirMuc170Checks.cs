using Amberline.AirCompanion;
using Amberline.Platform;

namespace Amberline.Tests.Air;

/// <summary>1.0.0.150 line: AIR 1.70's chat rooms reach the one conference the Platform's chat serves.</summary>
public static class AirMuc170Checks
{
    [Check("server.air170-chat-rooms-of-every-kind-use-the-served-conference")]
    public static void RoomsOfEveryKindUseTheServedConference()
    {
        var root = Path.Combine(Path.GetTempPath(), $"league-air170-muc-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            AirOverlay.Configure(root, AirOverlay.ParsePlatformUrl("http://127.0.0.1:8590"), 8393, 2299, 5232);
            foreach (var file in new[] { "lol.properties", "locale.properties" })
            {
                var lines = File.ReadAllLines(Path.Combine(root, file));
                // ChatController.createRoomJID: room@<conference>.<JABBER_DOMAIN>, the conference by room kind (determineConferenceName).
                foreach (var key in new[] { "xmpp_muc_conference_name", "xmpp_muc_global_name", "xmpp_muc_secure_conference_name" })
                {
                    var value = lines.Single(line => line.StartsWith(key + "=", StringComparison.Ordinal))[(key.Length + 1)..];
                    TestAssert.Equal(AirXmppHost.MucDomain, value + ".pvp.net", $"{file}: {key}");
                }
            }
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
        }
    }
}
