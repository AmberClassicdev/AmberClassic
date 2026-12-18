using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using RtmpSharp.IO;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 18 December 2026): the player's side of "stay signed in" (the platform's
/// <c>StaySignedIn</c>). After a login with the password the companion asks the platform for a token and keeps it in the server's
/// connections folder, encrypted for this Windows account (DPAPI); never the password. The next start of AIR gets <see cref="Scheme"/>
/// and the token as its two plain launch arguments, which the 1.52 client takes as partner credentials and logs in with, without its form.
/// Whether the token is kept is the client's own "remember" box (<c>GlobalPrefs.rememberLogin</c>, read by the line's start); the
/// "switch account" shortcut forgets it. A file that does not decrypt, or names another host, port or pin, counts as none.
/// </summary>
public static class StaySignedInFile
{
    /// <summary>The first launch argument and the queue payload's start; the platform's <c>StaySignedIn.Scheme</c>.</summary>
    public const string Scheme = "amber-stay";

    public const string StayPath = "/air/stay-signed-in";
    public const string ForgetPath = "/air/stay-signed-in/forget";
    private const string FileName = "stay-signed-in.dat";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly byte[] Entropy = Encoding.ASCII.GetBytes("Amberline.AirCompanion.StaySignedIn");

    private sealed record Saved(string Token, string User, string Host, int Port, string CertificateSha256);

    private sealed record Issued(string Token, string User);

    /// <summary>DIAGNOSTICS: the encryption (DPAPI for the current Windows account); a check off Windows swaps in its own.</summary>
    internal static Func<byte[], byte[]> Protect { get; set; } = bytes => Dpapi(bytes, protect: true);
    internal static Func<byte[], byte[]> Unprotect { get; set; } = bytes => Dpapi(bytes, protect: false);

    /// <summary>The token kept for this host, port and pin, or null.</summary>
    public static string? Read(string connectionsDirectory, AirRemoteInvitation invitation)
    {
        var saved = ReadSaved(connectionsDirectory);
        return saved is not null && string.Equals(saved.Host, invitation.Host, StringComparison.OrdinalIgnoreCase) && saved.Port == invitation.Port &&
            string.Equals(saved.CertificateSha256, invitation.CertificateSha25664hex, StringComparison.OrdinalIgnoreCase) && IsToken(saved.Token)
            ? saved.Token : null;
    }

    public static bool Exists(string connectionsDirectory) => File.Exists(PathOf(connectionsDirectory));

    /// <summary>
    /// The client's "remember" box as it last saved it (<c>GlobalPrefs.rememberLogin</c> in <c>preferences/global/global.properties</c>,
    /// written by LoginView.onIsLoginComplete); null without a file, or one that is not the stock AMF3 GlobalPrefs.
    /// </summary>
    public static bool? RememberLogin(string airRoot)
    {
        try
        {
            var path = LeaverDataRepair.GlobalPreferencesPath(airRoot);
            if (!File.Exists(path)) return null;
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length > LeaverDataRepair.MaxPreferenceBytes) return null;
            using var stream = new MemoryStream(bytes, writable: false);
            using var reader = new AmfReader(stream, new SerializationContext());
            return reader.ReadAmf3Item() is AsObject root && root.TypeName == LeaverDataRepair.GlobalPrefsAlias &&
                   root.TryGetValue("rememberLogin", out var value) && value is bool remember ? remember : null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException) { return null; }
    }

    /// <summary>The two plain launch arguments that make the 1.52 client log in with <paramref name="token"/>.</summary>
    public static string[] LaunchArguments(string token) => [Scheme, token];

    /// <summary>The token of a login-queue form whose payload is <c>amber-stay &lt;token&gt;</c>; null for any other form.</summary>
    internal static string? ReadLoginQueueForm(byte[] form)
    {
        var fields = QueryHelpers.ParseQuery(Encoding.UTF8.GetString(form));
        var payload = fields.TryGetValue("payload", out var values) ? values.ToString() : "";
        return payload.Length == Scheme.Length + 65 && payload.StartsWith(Scheme + " ", StringComparison.Ordinal) && IsToken(payload[(Scheme.Length + 1)..])
            ? payload[(Scheme.Length + 1)..] : null;
    }

    /// <summary>Asks the platform for a token for the login AIR just used and keeps it. The login is used for this one request only.</summary>
    internal static async Task IssueAsync(HttpClient client, AirRemoteInvitation invitation, string connectionsDirectory,
        RemoteSignIn.Credentials credentials, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(UriOf(invitation, StayPath),
            new { username = credentials.Username, password = credentials.Password }, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var issued = await response.Content.ReadFromJsonAsync<Issued>(Json, cancellationToken).ConfigureAwait(false);
        if (issued is null || !IsToken(issued.Token)) throw new IOException("The platform's stay-signed-in reply carried no valid token.");
        Write(connectionsDirectory, new Saved(issued.Token, issued.User, invitation.Host, invitation.Port, invitation.CertificateSha25664hex));
    }

    /// <summary>
    /// Forgets the kept token: the file goes first, then the platform is told (once, within a few seconds; offline, the token stays valid on
    /// the server but this PC no longer has it). Returns what happened, for the log.
    /// </summary>
    public static async Task<string> ForgetAsync(string connectionsDirectory, AirRemoteInvitation invitation, CancellationToken cancellationToken = default)
    {
        var token = ReadSaved(connectionsDirectory)?.Token;
        try { File.Delete(PathOf(connectionsDirectory)); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { return "stay-signed-in: the file could not be removed (" + exception.Message + ")"; }
        if (!IsToken(token)) return "stay-signed-in: nothing kept";
        try
        {
            using var client = AirRemoteProxy.CreatePinnedClient(Convert.FromHexString(invitation.CertificateSha25664hex));
            client.Timeout = TimeSpan.FromSeconds(5);
            using var response = await client.PostAsJsonAsync(UriOf(invitation, ForgetPath), new { stayToken = token }, cancellationToken).ConfigureAwait(false);
            return response.IsSuccessStatusCode ? "stay-signed-in: forgotten here and on the server"
                : $"stay-signed-in: forgotten here; the server answered {(int)response.StatusCode}";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or IOException or FormatException)
        {
            return $"stay-signed-in: forgotten here; the server was not reached ({exception.GetType().Name})";
        }
    }

    private static Uri UriOf(AirRemoteInvitation invitation, string path) =>
        new(new UriBuilder(Uri.UriSchemeHttps, invitation.Host, invitation.Port).Uri, path);

    private static string PathOf(string connectionsDirectory) => Path.Combine(connectionsDirectory, FileName);

    private static bool IsToken(string? value) => value is { Length: 64 } && value.All(char.IsAsciiHexDigit);

    private static Saved? ReadSaved(string connectionsDirectory)
    {
        try
        {
            var path = PathOf(connectionsDirectory);
            return File.Exists(path) ? JsonSerializer.Deserialize<Saved>(Unprotect(File.ReadAllBytes(path)), Json) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or CryptographicException
                                              or PlatformNotSupportedException) { return null; }
    }

    private static void Write(string connectionsDirectory, Saved saved)
    {
        Directory.CreateDirectory(connectionsDirectory);
        var path = PathOf(connectionsDirectory);
        File.WriteAllBytes(path + ".tmp", Protect(JsonSerializer.SerializeToUtf8Bytes(saved, Json)));
        File.Move(path + ".tmp", path, overwrite: true);
    }

    // DPAPI through crypt32 (no package): the data is readable only by this Windows account on this PC.
    private static byte[] Dpapi(byte[] data, bool protect)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("DPAPI is Windows only.");
        var input = Pin(data);
        var entropy = Pin(Entropy);
        try
        {
            const int UiForbidden = 0x1;
            var ok = protect
                ? CryptProtectData(ref input.Blob, null, ref entropy.Blob, IntPtr.Zero, IntPtr.Zero, UiForbidden, out var output)
                : CryptUnprotectData(ref input.Blob, IntPtr.Zero, ref entropy.Blob, IntPtr.Zero, IntPtr.Zero, UiForbidden, out output);
            if (!ok) throw new CryptographicException(Marshal.GetLastWin32Error());
            try
            {
                var result = new byte[output.Size];
                Marshal.Copy(output.Data, result, 0, output.Size);
                return result;
            }
            finally { LocalFree(output.Data); }
        }
        finally
        {
            input.Handle.Free();
            entropy.Handle.Free();
        }
    }

    private static (GCHandle Handle, DataBlob Blob) Pin(byte[] data)
    {
        var handle = GCHandle.Alloc(data, GCHandleType.Pinned);
        return (handle, new DataBlob { Size = data.Length, Data = handle.AddrOfPinnedObject() });
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob
    {
        public int Size;
        public IntPtr Data;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(ref DataBlob dataIn, string? description, ref DataBlob entropy, IntPtr reserved, IntPtr prompt,
        int flags, out DataBlob dataOut);

    [DllImport("crypt32.dll", SetLastError = true)]
    private static extern bool CryptUnprotectData(ref DataBlob dataIn, IntPtr description, ref DataBlob entropy, IntPtr reserved, IntPtr prompt,
        int flags, out DataBlob dataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr handle);
}
