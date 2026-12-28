using System.Net;
using System.Text.Json;
using Amberline.Platform;
using Amberline.Data;
using static Amberline.Tests.Air.HostInviteChecks;
using static Amberline.Tests.Air.HostModeChecks;

namespace Amberline.Tests.Air;

/// <summary>
/// NOT RETAIL (Amber addition): the sign-in limits of the friends' port over the full Platform, with visitors who come through a web server
/// on the same PC (X-Forwarded-For), attempts sent together and attempts on one login from many addresses.
/// </summary>
public static class SignInLimitChecks150
{
    private const string Password = "Correct-horse-11", Wrong = "Wrong-password-11";

    [Check("server.sign-in-limits-visitors", TimeoutSeconds = 300)]
    public static void OneVisitorDoesNotUseUpTheOthersAttempts() => PlatformAsync("league-sign-in-visitors", async person =>
    {
        for (var i = 1; i <= 10; i++) TestAssert.Equal("invalid_credentials", await SignInAsync(person, "203.0.113.1", "nobody1", Wrong), $"attempt {i} of 10");
        TestAssert.Equal("attempt_rate_too_fast", await SignInAsync(person, "203.0.113.1", "user1", Password), "the visitor's 11th attempt waits");
        TestAssert.Equal("LOGIN", await SignInAsync(person, "203.0.113.2", "user1", Password), "another visitor signs in");
        TestAssert.Equal("attempt_rate_too_fast", await SignInAsync(person, "203.0.113.2, 203.0.113.1", "user1", Password),
            "an address the visitor wrote themselves is not believed");
    }).GetAwaiter().GetResult();

    [Check("server.sign-in-limits-together", TimeoutSeconds = 300)]
    public static void AttemptsSentTogetherAreCounted() => PlatformAsync("league-sign-in-together", async person =>
    {
        var answers = await Task.WhenAll(Enumerable.Range(0, 60).Select(_ => SignInAsync(person, "203.0.113.5", "user1", Wrong)));
        TestAssert.Equal(10, answers.Count(answer => answer == "invalid_credentials"), "ten of the attempts sent together are checked");
        TestAssert.Equal(50, answers.Count(answer => answer == "attempt_rate_too_fast"), "the others wait");
    }).GetAwaiter().GetResult();

    [Check("server.sign-in-limits-per-login", TimeoutSeconds = 300)]
    public static void OneLoginIsNotGuessedFromManyAddresses() => PlatformAsync("league-sign-in-login", async person =>
    {
        TestAssert.Equal("LOGIN", await SignInAsync(person, "203.0.113.2", "user1", Password), "the owner signs in at home");
        for (var i = 0; i < 30; i++)
            TestAssert.Equal("invalid_credentials", await SignInAsync(person, $"198.51.100.{1 + i / 6}", "user1", Wrong), $"attempt {i + 1} of 30");
        TestAssert.Equal("attempt_rate_too_fast", await SignInAsync(person, "198.51.100.77", " USER1 ", Wrong), "the 31st attempt waits, from a new address too");
        TestAssert.Equal("LOGIN", await SignInAsync(person, "203.0.113.2", "user1", Password), "the owner still signs in at home");
        TestAssert.Equal("LOGIN", await SignInAsync(person, "198.51.100.77", "user2", Password), "another login is not held back");
    }).GetAwaiter().GetResult();

    private static async Task PlatformAsync(string prefix, Func<HttpClient, Task> body)
    {
        var saved = new[] { "GAME_DATA_ROOT", "AIR_CLIENT_ROOT" }.ToDictionary(name => name, Environment.GetEnvironmentVariable);
        // A new login takes its first champion from the champion list: read it the suite's way first (see HostInviteChecks).
        _ = ChampionCatalog.All.Count;
        var home = Home.Create(prefix);
        long hostId;
        using (var store = new PlatformAccounts(home.Loop.Paths.Data))
        {
            hostId = store.RegisterPublic("host_one", Password, "Host One").Id;
            store.RegisterPublic("user1", Password, "User One");
            store.RegisterPublic("user2", Password, "User Two");
        }
        WriteSettings(home, new { serverName = "Test Server", publicHost = "play.example.test", addressSource = HostAddress.Typed, hostAccount = hostId });
        var run = Task.Run(() => HostMode.RunAsync(home.Loop));
        try
        {
            using var browser = HostSessionChecks.Browser(home);
            await WaitForHealthAsync(browser, "ready", run);
            using var person = HostSelfRegistrationChecks.Person(home, IPAddress.Loopback);
            await body(person);
        }
        finally
        {
            await home.StopAsync(run);
            foreach (var pair in saved) Environment.SetEnvironmentVariable(pair.Key, pair.Value);
        }
        Delete(home.Root);
    }

    /// <summary>The client's sign-in through the web server: <c>LOGIN</c>, or the reason it was refused.</summary>
    private static async Task<string> SignInAsync(HttpClient person, string forwardedFor, string username, string password)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Amberline.Platform.Program.LoginQueuePath)
        {
            Content = new FormUrlEncodedContent([new("payload", $"user={username},password={password}")]),
        };
        request.Headers.Add("X-Forwarded-For", forwardedFor);
        using var answer = await person.SendAsync(request);
        var reply = JsonDocument.Parse(await answer.Content.ReadAsStringAsync()).RootElement;
        return reply.GetProperty("status").GetString() == "LOGIN" ? "LOGIN" : reply.GetProperty("reason").GetString()!;
    }
}
