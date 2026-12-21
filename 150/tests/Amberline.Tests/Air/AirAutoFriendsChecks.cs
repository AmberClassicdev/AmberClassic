using Amberline.Platform;
using static Amberline.Tests.Air.AirSocialChecks;

namespace Amberline.Tests.Air;

/// <summary>
/// NOT RETAIL (owner's ask, 20 December 2026): every player is on every other player's friend list without a request
/// (AirXmppHost.AutoFriends, PlatformSocialStore.LinkEveryone).
/// </summary>
public static class AirAutoFriendsChecks
{
    [Check("server.p150-chat-makes-every-player-a-friend")]
    public static void EveryPlayerIsAFriend() => EveryPlayerAsync().GetAwaiter().GetResult();

    private static async Task EveryPlayerAsync()
    {
        var directory = Path.Combine(Path.GetTempPath(), "league-air-autofriends-" + Guid.NewGuid().ToString("N"));
        using var accounts = new PlatformAccounts(Path.Combine(directory, "accounts"));
        var sessions = new PlatformSessions(accounts);
        var alice = accounts.RegisterPublic("autoalice", "testing-password", "Alice");
        var bob = accounts.RegisterPublic("autobob", "testing-password", "Bob");
        var gone = accounts.RegisterPublic("autogone", "testing-password", "Gone");
        accounts.RemoveAccess(gone.Id);
        Authenticate(accounts, sessions, alice, "alice");
        Authenticate(accounts, sessions, bob, "bob");
        var social = Path.Combine(directory, "social");

        await using (var host = new AirXmppHost(accounts, sessions, social, 0))
        {
            await host.StartAsync();
            await using var a = await SocialClient.ConnectAsync(host.Port, alice, sessions, "alice");
            var first = await a.RosterAsync("first");
            TestAssert.True(first.Contains(Jid(bob), StringComparison.Ordinal) && first.Contains("subscription='both'", StringComparison.Ordinal),
                "an offline player is already a mutual friend at the first login");
            TestAssert.False(first.Contains(Jid(gone), StringComparison.Ordinal), "a login whose access was removed is left out");

            await using var b = await SocialClient.ConnectAsync(host.Port, bob, sessions, "bob");
            TestAssert.True((await b.RosterAsync("bob")).Contains(Jid(alice), StringComparison.Ordinal), "the other side has the friend too");
            await a.SendAsync("<presence><status>here</status></presence>");
            await b.SendAsync("<presence><status>there</status></presence>");
            TestAssert.True((await a.ReadUntilAsync("there")).Contains(Jid(bob) + "/xiff", StringComparison.Ordinal),
                "the friend's presence reaches the online player");

            // A player who signs up while another is online appears on that player's list at once (roster push).
            var carol = accounts.RegisterPublic("autocarol", "testing-password", "Carol");
            Authenticate(accounts, sessions, carol, "carol");
            await using var c = await SocialClient.ConnectAsync(host.Port, carol, sessions, "carol");
            var pushed = await a.ReadUntilAsync(Jid(carol));
            TestAssert.True(pushed.Contains("jabber:iq:roster", StringComparison.Ordinal), "the new player is pushed in a roster set");
            var carolRoster = await c.RosterAsync("carol");
            TestAssert.True(carolRoster.Contains(Jid(alice), StringComparison.Ordinal) && carolRoster.Contains(Jid(bob), StringComparison.Ordinal),
                "the new player has every player");

            // Removing a friend is kept: the pair is made only once.
            await a.SendAsync($"<presence to='{Jid(bob)}' type='unsubscribe'/>");
            await a.ReadUntilAsync("subscription='remove'");
        }

        await using (var host = new AirXmppHost(accounts, sessions, social, 0))
        {
            await host.StartAsync();
            await using var a = await SocialClient.ConnectAsync(host.Port, alice, sessions, "alice");
            var again = await a.RosterAsync("again");
            TestAssert.False(again.Contains(Jid(bob), StringComparison.Ordinal), "a removed friend does not come back at the next login");
            TestAssert.True(again.Contains("name='Carol'", StringComparison.Ordinal), "the other friends stay");
        }
    }
}
