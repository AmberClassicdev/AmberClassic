using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Amberline.AirCompanion;
using Amberline.Platform;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using RtmpSharp.IO;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL (Amber Classic, 18 December 2026): "stay signed in" for the friends' 1.52 clients: the platform's tokens
/// (<see cref="StaySignedIn"/>), the companion's kept token and its partner login through the real proxy (<see cref="StaySignedInFile"/>),
/// the client's "remember" box, the usual start's arguments, and the login box's label in the locale bundles (<see cref="AirLoginLabel"/>).
/// </summary>
public static class StaySignedInChecks
{
    [Check("server.stay-signed-in-tokens")]
    public static void Tokens()
    {
        var root = NewRoot();
        using var accounts = new PlatformAccounts(root);
        var friend = accounts.RegisterPublic("friend_login", "correct-horse-1", "Friend");
        var other = accounts.RegisterPublic("other_login", "correct-horse-2", "Other");
        var stay = new StaySignedIn(root);
        var token = stay.Issue(accounts.Stored(friend.Id)!);
        TestAssert.Equal(friend.Id, stay.AccountFor(token, accounts.Stored)?.Id, "a fresh token logs its account in");
        TestAssert.Equal(friend.Id, new StaySignedIn(root).AccountFor(token, accounts.Stored)?.Id, "tokens survive a restart (stored as digests)");
        TestAssert.False(File.ReadAllText(Path.Combine(root, "stay-signed-in.json")).Contains(token, StringComparison.OrdinalIgnoreCase),
            "the store never holds the raw token");
        TestAssert.True(stay.AccountFor(new string('0', 64), accounts.Stored) is null, "an unknown token is refused");
        TestAssert.True(stay.AccountFor("not-a-token", accounts.Stored) is null, "a malformed token is refused");
        var others = stay.Issue(accounts.Stored(other.Id)!);
        // A new password is a new salt and hash in the store (PlatformAccounts.SetPassword): seen through a store that returns them.
        PlatformAccount? Changed(long id) => accounts.Stored(id) is { } stored && id == friend.Id
            ? stored with { Salt = new string('1', 32), PasswordHash = new string('2', 64) } : accounts.Stored(id);
        TestAssert.True(stay.AccountFor(token, Changed) is null, "a new password ends the account's tokens");
        TestAssert.True(stay.AccountFor(token, id => accounts.Stored(id) is { } found ? found with { AccessRemovedAt = DateTimeOffset.UtcNow } : null) is null,
            "a removed login's tokens are refused");
        TestAssert.Equal(other.Id, stay.AccountFor(others, accounts.Stored)?.Id, "another account's token is untouched");
        stay.Forget(others);
        TestAssert.True(stay.AccountFor(others, accounts.Stored) is null, "a forgotten token is refused");
        var kept = Enumerable.Range(0, StaySignedIn.PerAccount + 2).Select(_ => stay.Issue(accounts.Stored(friend.Id)!)).ToList();
        TestAssert.True(stay.AccountFor(kept[0], accounts.Stored) is null, "past the per-account limit the oldest token goes");
        TestAssert.Equal(friend.Id, stay.AccountFor(kept[^1], accounts.Stored)?.Id, "the newest token stays");
        TestAssert.Equal(kept[^1], StaySignedIn.TokenOf(StaySignedIn.Scheme + " " + kept[^1]), "the partner payload carries the token");
        TestAssert.True(StaySignedIn.TokenOf("user=friend_login,password=correct-horse-1") is null, "a password payload is not a token");
        TestAssert.True(StaySignedIn.TokenOf(StaySignedIn.Scheme + " " + kept[^1] + " x") is null, "nothing after the token");
        TestAssert.Equal(StaySignedIn.Scheme, StaySignedInFile.Scheme, "the companion and the platform agree on the scheme");
        TestAssert.Equal(AirRemoteTunnel.StayPath, StaySignedInFile.StayPath, "and on the issue path");
        TestAssert.Equal(AirRemoteTunnel.StayForgetPath, StaySignedInFile.ForgetPath, "and on the forget path");
        TestAssert.True(AirRemoteTunnel.IsPublicPath(AirRemoteTunnel.StayPath) && AirRemoteTunnel.IsPublicPath(AirRemoteTunnel.StayForgetPath),
            "the friends' port serves both");
    }

    [Check("server.stay-signed-in-partner-login", Serial = true)]
    public static void PartnerLogin() => PartnerLoginAsync().GetAwaiter().GetResult();

    private static async Task PartnerLoginAsync()
    {
        var (protect, unprotect) = (StaySignedInFile.Protect, StaySignedInFile.Unprotect);
        // Off Windows there is no DPAPI: a reversible stand-in that still changes the bytes.
        StaySignedInFile.Protect = bytes => bytes.Select(b => (byte)(b ^ 0x5A)).ToArray();
        StaySignedInFile.Unprotect = StaySignedInFile.Protect;
        try
        {
            using var certificate = CreateCertificate();
            using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var root = NewRoot();
            using var rtmp = new TcpListener(IPAddress.Loopback, 0);
            using var chat = new TcpListener(IPAddress.Loopback, 0);
            rtmp.Start();
            chat.Start();
            await using var platform = await Platform.StartAsync(root, certificate, ((IPEndPoint)rtmp.LocalEndpoint).Port,
                ((IPEndPoint)chat.LocalEndpoint).Port, stop.Token);
            var connections = Path.Combine(root, "connections");
            var invitation = new AirRemoteInvitation("127.0.0.1", platform.RemotePort, "", certificate.GetCertHashString(HashAlgorithmName.SHA256));

            // A login with the password: the companion keeps a token for the next start, encrypted, never the password.
            await using (var first = await AirRemoteProxy.StartWithPortsAsync(invitation, FreePort(), FreePort(), FreePort(), stop.Token, connections))
                TestAssert.Equal(HttpStatusCode.OK, (await PostAsync(first.HttpPort, "user=friend_login,password=correct-horse-1")).Status, "the password login succeeds");
            var token = StaySignedInFile.Read(connections, invitation);
            TestAssert.True(token is { Length: 64 }, "the password login leaves a kept token");
            var file = await File.ReadAllBytesAsync(Path.Combine(connections, "stay-signed-in.dat"));
            TestAssert.False(Encoding.UTF8.GetString(file).Contains(token!, StringComparison.Ordinal), "the kept file is encrypted");
            TestAssert.False(Encoding.UTF8.GetString(StaySignedInFile.Unprotect(file)).Contains("correct-horse-1", StringComparison.Ordinal), "and holds no password");
            TestAssert.True(StaySignedInFile.Read(connections, invitation with { Port = invitation.Port + 1 }) is null, "a token is only for its host, port and pin");
            TestAssert.Equal(new[] { StaySignedInFile.Scheme, token! }, StaySignedInFile.LaunchArguments(token!), "the two plain launch arguments");

            // The next start, with no bearer cached: AIR posts the partner payload; the queue answers LOGIN with the user name, and the proxy
            // signs the tunnels in with the kept token.
            File.Delete(Path.Combine(connections, "remote-token.json"));
            await using (var second = await AirRemoteProxy.StartWithPortsAsync(invitation, FreePort(), FreePort(), FreePort(), stop.Token, connections))
            {
                var reply = await PostAsync(second.HttpPort, StaySignedInFile.Scheme + " " + token);
                TestAssert.Equal(HttpStatusCode.OK, reply.Status, "the partner login succeeds");
                TestAssert.True(reply.Body.Contains("\"user\":\"friend_login\"", StringComparison.Ordinal), "the queue names the account");
                TestAssert.True(File.Exists(Path.Combine(connections, "remote-token.json")), "the tunnels' bearer comes from the kept token");
                await TunnelCarriesBytesAsync(second.RtmpPort, rtmp, stop.Token);
                TestAssert.Equal(platform.Friend, platform.LastTunnelAccount, "the tunnel carries friend_login's bearer");
                TestAssert.Equal(HttpStatusCode.Forbidden, (await PostAsync(second.HttpPort, StaySignedInFile.Scheme + " " + new string('0', 64))).Status,
                    "an unknown token is refused like a wrong password");
            }

            // The "switch account" shortcut: the token goes here and on the server.
            var forgotten = await StaySignedInFile.ForgetAsync(connections, invitation, stop.Token);
            TestAssert.True(forgotten.Contains("on the server", StringComparison.Ordinal), "forgotten on both sides: " + forgotten);
            TestAssert.False(StaySignedInFile.Exists(connections), "the kept file is gone");
            await using var third = await AirRemoteProxy.StartWithPortsAsync(invitation, FreePort(), FreePort(), FreePort(), stop.Token, connections);
            TestAssert.Equal(HttpStatusCode.Forbidden, (await PostAsync(third.HttpPort, StaySignedInFile.Scheme + " " + token)).Status,
                "a forgotten token no longer logs in");
        }
        finally
        {
            StaySignedInFile.Protect = protect;
            StaySignedInFile.Unprotect = unprotect;
        }
    }

    [Check("server.stay-signed-in-remember-box")]
    public static void RememberBox()
    {
        var air = NewRoot();
        TestAssert.True(StaySignedInFile.RememberLogin(air) is null, "no preferences yet: unknown");
        WritePrefs(air, true);
        TestAssert.Equal(true, StaySignedInFile.RememberLogin(air), "the ticked box");
        WritePrefs(air, false);
        TestAssert.Equal(false, StaySignedInFile.RememberLogin(air), "the unticked box");
        File.WriteAllBytes(LeaverDataRepair.GlobalPreferencesPath(air), [1, 2, 3]);
        TestAssert.True(StaySignedInFile.RememberLogin(air) is null, "a file that is not GlobalPrefs: unknown");
    }

    [Check("server.stay-signed-in-usual-start-arguments", Serial = true)]
    public static void UsualStartArguments() => UsualStartArgumentsAsync().GetAwaiter().GetResult();

    private static async Task UsualStartArgumentsAsync()
    {
        var (protect, unprotect) = (StaySignedInFile.Protect, StaySignedInFile.Unprotect);
        StaySignedInFile.Protect = bytes => bytes.Select(b => (byte)(b ^ 0x5A)).ToArray();
        StaySignedInFile.Unprotect = StaySignedInFile.Protect;
        try
        {
            var root = NewRoot();
            var air = Path.Combine(root, "air");
            Directory.CreateDirectory(air);
            // Nothing listens there: the forget's call to the server fails at once, and the file still goes.
            var invitation = new AirRemoteInvitation("127.0.0.1", FreePort(), "", new string('b', 64));
            var stage = new Amberline.AirCompanion.Program.DesktopStage(root, air, Path.Combine(root, "game.exe"), "", "", 0, 8393, invitation);
            var token = new string('c', 64);
            TestAssert.Equal(new[] { "--savePassword=false" }, await Amberline.AirCompanion.Program.UsualStartArgumentsAsync(stage, CancellationToken.None),
                "no kept token: the login form, without the saved password");
            WriteKept(Path.Combine(root, "connections"), token, invitation);
            WritePrefs(air, true);
            TestAssert.Equal(new[] { "--savePassword=false", StaySignedInFile.Scheme, token },
                await Amberline.AirCompanion.Program.UsualStartArgumentsAsync(stage, CancellationToken.None), "a kept token with the box ticked: the partner login");
            WritePrefs(air, false);
            TestAssert.Equal(new[] { "--savePassword=false" }, await Amberline.AirCompanion.Program.UsualStartArgumentsAsync(stage, CancellationToken.None),
                "the box unticked: no partner login");
            TestAssert.False(StaySignedInFile.Exists(Path.Combine(root, "connections")), "and the token is forgotten");

            // The language window's Switch account button: the kept token goes (ticked box or not), the login form shows, and it is asked once.
            WriteKept(Path.Combine(root, "connections"), token, invitation);
            WritePrefs(air, true);
            Amberline.AirCompanion.GameLanguage.SwitchAccountRequested = true;
            TestAssert.Equal(new[] { "--savePassword=false" }, await Amberline.AirCompanion.Program.UsualStartArgumentsAsync(stage, CancellationToken.None),
                "Switch account: the login form, not the kept login");
            TestAssert.False(StaySignedInFile.Exists(Path.Combine(root, "connections")), "Switch account forgets the token");
            TestAssert.False(Amberline.AirCompanion.GameLanguage.SwitchAccountRequested, "and the request is used up");

            // The arguments reach the client: a packaged client takes them as they are (ADL takes them after "--").
            await File.WriteAllBytesAsync(Path.Combine(air, "LolClient.exe"), [0x4D, 0x5A]);
            var start = Amberline.AirCompanion.Program.CreateAirStartInfo(air, ["--savePassword=false", StaySignedInFile.Scheme, token]);
            TestAssert.Equal(new[] { "--savePassword=false", StaySignedInFile.Scheme, token }, start.ArgumentList.ToArray(), "the packaged client's arguments");
            TestAssert.Equal(0, Amberline.AirCompanion.Program.CreateAirStartInfo(air).ArgumentList.Count, "no arguments when none are given");
        }
        finally
        {
            StaySignedInFile.Protect = protect;
            StaySignedInFile.Unprotect = unprotect;
        }
    }

    [Check("server.air-login-label")]
    public static void LoginLabel()
    {
        var root = NewRoot();
        // 1.0.0.150 line: AIR 1.70's login bundles (assets\locale\login\login-<locale>.swf).
        var folder = Path.Combine(root, "assets", "locale", "login");
        Directory.CreateDirectory(folder);
        var (file, stock, label) = AirLoginLabel.Labels.Single(entry => entry.File == "login-fr_FR.swf");
        var original = Bundle(stock);
        File.WriteAllBytes(Path.Combine(folder, file), original);
        TestAssert.Equal("login label: 1 changed, 0 ready, 0 left as they are", AirLoginLabel.Apply(root), "the stock text changes");
        var changed = File.ReadAllBytes(Path.Combine(folder, file));
        TestAssert.Equal(Inflate(Bundle(label)), Inflate(changed), "the bundle is the same one with the new text (lengths included)");
        TestAssert.Equal(BitConverter.ToUInt32(changed, 4), (uint)(Inflate(changed).Length + 8), "the header's length follows");
        TestAssert.Equal("login label: 0 changed, 1 ready, 0 left as they are", AirLoginLabel.Apply(root), "a second start changes nothing");
        File.WriteAllBytes(Path.Combine(folder, file), Bundle("Another text"));
        TestAssert.Equal("login label: 0 changed, 0 ready, 1 left as they are", AirLoginLabel.Apply(root), "another text is left as it is");
    }

    /// <summary>
    /// 1.0.0.150 line (owner, 20 December 2026): with AIR_CLIENT_ROOT set to a stock 1.70 client, each of its eleven login bundles is a
    /// copy that the label table knows: the stock text changes to the label and reads back, and a second start finds it ready.
    /// </summary>
    [Check("server.air170-login-label-stock-bundles")]
    public static void LoginLabelStockBundles()
    {
        var air = Environment.GetEnvironmentVariable("AIR_CLIENT_ROOT");
        var stock = string.IsNullOrEmpty(air) ? "" : Path.Combine(air, "assets", "locale", "login");
        if (!Directory.Exists(stock)) return;
        var root = NewRoot();
        var folder = Path.Combine(root, "assets", "locale", "login");
        Directory.CreateDirectory(folder);
        // The Chinese bundles come in their language packs, not in the stock client.
        var labels = AirLoginLabel.Labels.Where(entry => !entry.File.Contains("zh_") || File.Exists(Path.Combine(stock, entry.File))).ToArray();
        foreach (var (file, _, _) in labels) File.Copy(Path.Combine(stock, file), Path.Combine(folder, file));
        TestAssert.Equal($"login label: {labels.Length} changed, 0 ready, 0 left as they are", AirLoginLabel.Apply(root), "every stock 1.70 bundle changes");
        TestAssert.Equal($"login label: 0 changed, {labels.Length} ready, 0 left as they are", AirLoginLabel.Apply(root), "a second start changes nothing");
    }

    /// <summary>A minimal compressed SWF: one DoABC whose pool is the key and <paramref name="value"/>, and code that pushes them in turn.</summary>
    private static byte[] Bundle(string value)
    {
        var abc = new List<byte> { 16, 0, 46, 0, 0, 0, 0, 3 };
        foreach (var text in new[] { "login_checkbox_rememberUsername", value })
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            abc.Add((byte)bytes.Length);
            abc.AddRange(bytes);
        }
        abc.AddRange(new byte[] { 0x2C, 1, 0x2C, 2, 0x61, 0x47 });
        var tag = new List<byte> { 0, 0, 0, 0 };
        tag.AddRange(Encoding.ASCII.GetBytes("bundle\0"));
        tag.AddRange(abc);
        var body = new List<byte> { 0x00, 0, 24, 1, 0 };
        body.AddRange(BitConverter.GetBytes((ushort)((82 << 6) | 0x3F)));
        body.AddRange(BitConverter.GetBytes((uint)tag.Count));
        body.AddRange(tag);
        body.AddRange(new byte[] { 0, 0 });
        using var stream = new MemoryStream();
        stream.Write("CWS"u8);
        stream.WriteByte(10);
        stream.Write(BitConverter.GetBytes((uint)(body.Count + 8)));
        using (var zlib = new ZLibStream(stream, CompressionLevel.Optimal, leaveOpen: true)) zlib.Write(body.ToArray());
        return stream.ToArray();
    }

    private static byte[] Inflate(byte[] swf)
    {
        using var input = new MemoryStream(swf, 8, swf.Length - 8);
        using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        using var body = new MemoryStream();
        zlib.CopyTo(body);
        return body.ToArray();
    }

    private static void WritePrefs(string air, bool remember)
    {
        var path = LeaverDataRepair.GlobalPreferencesPath(air);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = File.Create(path);
        using var writer = new AmfWriter(stream, new SerializationContext());
        writer.WriteAmf3Item(new AsObject(LeaverDataRepair.GlobalPrefsAlias)
        {
            ["mute"] = false, ["loginName"] = "Login", ["rememberLogin"] = remember, ["volume"] = 0.8,
        });
    }

    /// <summary>A kept token as the companion writes it (the same JSON fields, through the current protector).</summary>
    private static void WriteKept(string connections, string token, AirRemoteInvitation invitation)
    {
        Directory.CreateDirectory(connections);
        var json = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new
        {
            token, user = "friend_login", host = invitation.Host, port = invitation.Port, certificateSha256 = invitation.CertificateSha25664hex,
        });
        File.WriteAllBytes(Path.Combine(connections, "stay-signed-in.dat"), StaySignedInFile.Protect(json));
    }

    private static async Task<(HttpStatusCode Status, string Body)> PostAsync(int proxyPort, string payload)
    {
        using var client = new HttpClient();
        using var content = new FormUrlEncodedContent(new Dictionary<string, string> { ["payload"] = payload });
        using var response = await client.PostAsync($"http://127.0.0.1:{proxyPort}{Platform.LoginPath}", content);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private static async Task TunnelCarriesBytesAsync(int proxyPort, TcpListener backend, CancellationToken cancellationToken)
    {
        var payload = new byte[] { 0x4C, 0x00, 0xA5, 0xFF };
        var accepted = backend.AcceptTcpClientAsync(cancellationToken).AsTask();
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, proxyPort, cancellationToken);
        await client.GetStream().WriteAsync(payload, cancellationToken);
        using var server = await accepted.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        var buffer = new byte[payload.Length];
        var read = 0;
        while (read < buffer.Length)
        {
            var count = await server.GetStream().ReadAsync(buffer.AsMemory(read), cancellationToken);
            if (count == 0) break;
            read += count;
        }
        TestAssert.Equal(payload, buffer, "a tunnel opened after the partner login carries its bytes");
    }

    /// <summary>The platform side: the real login queue, sign-in and tunnels on a pinned HTTPS listener, with "stay signed in".</summary>
    private sealed class Platform : IAsyncDisposable
    {
        public const string LoginPath = "/login-queue/rest/queue/authenticate";
        private readonly PlatformAccounts accounts;
        private readonly WebApplication app;
        private long lastTunnelAccount;

        private Platform(PlatformAccounts accounts, WebApplication app, int remotePort)
        {
            this.accounts = accounts;
            this.app = app;
            RemotePort = remotePort;
        }

        public int RemotePort { get; }
        public long Friend { get; private init; }
        public long LastTunnelAccount => Interlocked.Read(ref lastTunnelAccount);

        public static async Task<Platform> StartAsync(string root, X509Certificate2 certificate, int rtmpPort, int chatPort, CancellationToken cancellationToken)
        {
            var accounts = new PlatformAccounts(root);
            var friend = accounts.RegisterPublic("friend_login", "correct-horse-1", "Friend");
            var sessions = new PlatformSessions(accounts);
            var access = new AirRemoteAccess(root);
            var stay = new StaySignedIn(root);
            var remotePort = FreePort();
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = [] });
            builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, remotePort, listen => listen.UseHttps(certificate)));
            var app = builder.Build();
            var platform = new Platform(accounts, app, remotePort) { Friend = friend.Id };
            app.Use(async (context, next) =>
            {
                if (context.Request.Path == AirRemoteTunnel.Path && context.Request.Headers.Authorization.ToString() is { Length: 71 } header &&
                    access.AccountFor(header[7..]) is { } account)
                    Interlocked.Exchange(ref platform.lastTunnelAccount, account);
                await next(context);
            });
            app.MapPost(LoginPath, (Delegate)((HttpContext context) => Amberline.Platform.Program.AuthenticateAsync(context, accounts, sessions, access, stay)));
            AirRemoteTunnel.MapSignIn(app, accounts, access, stay);
            AirRemoteTunnel.Map(app, access, rtmpPort, chatPort);
            await app.StartAsync(cancellationToken);
            return platform;
        }

        public async ValueTask DisposeAsync()
        {
            await app.StopAsync();
            await app.DisposeAsync();
            accounts.Dispose();
        }
    }

    private static X509Certificate2 CreateCertificate()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=stay-signed-in-check", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(names.Build());
        using var generated = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(1));
        return X509CertificateLoader.LoadPkcs12(generated.Export(X509ContentType.Pfx), null);
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static string NewRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "stay-signed-in-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }
}
