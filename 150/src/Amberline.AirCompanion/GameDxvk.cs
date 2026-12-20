using System.Formats.Tar;
using System.Globalization;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (1.0.0.150 line, owner's ask of 20 December 2026: "inclure DXVK pour rendre league plus fluide", the picture stutters; owner's choice on
/// the same day: on for every Windows player, taken off by itself when the game fails with it). Puts DXVK's 32-bit <c>d3d9.dll</c> beside
/// <c>League of Legends.exe</c>, so that the game's Direct3D 9 runs on Vulkan.
/// <para>
/// Why the game folder works: <c>League of Legends.exe</c> 1.0.0.150 is a 32-bit program that imports <c>d3d9.dll</c> (<c>Direct3DCreate9</c>) in its
/// import table, and d3d9.dll is not one of Windows' KnownDLLs, so Windows loads the copy in the program's own folder first. This line's game runs
/// loose from that folder (<see cref="CompanionLine.PrepareLayout"/>). The Cg runtime beside it (<c>cgD3D9.dll</c>) works on the device the game makes.
/// </para>
/// <para>
/// Version: DXVK 2.7.1 (30 August 2025), not 3.x: 3.x needs Vulkan 1.4 drivers, 2.7.1 Vulkan 1.3, so more players' PCs run it. The release archive
/// comes from DXVK's own GitHub release, pinned by size and SHA-256 (downloaded and hashed on 20 December 2026), and only its <c>x32\d3d9.dll</c> is
/// used, pinned too. DXVK is not officially supported on Windows by its authors; that is why it is checked and taken off by itself.
/// </para>
/// <para>
/// When it is not put: on Wine (Linux players' Proton chooses its own Direct3D, linux.sh), when no Vulkan device of 1.3 or later is found (checked
/// again at each start, so a driver update brings it), when the folder holds a <c>d3d9.dll</c> that is not this one (the player's own), and when
/// <see cref="StateFile"/> says off.
/// </para>
/// <para>
/// When it is taken off for good on this PC (<see cref="StateFile"/> "off", deleted by the player to try again): after the game ran with it and
/// either left a crash report (<c>&lt;date&gt;_League of Legends.log</c> beside the exe, BugSplat's "caused ACCESS_VIOLATION" text) or its r3dlog
/// (<c>Logs\Game - R3d Logs</c>) holds one of the exe's own Direct3D failure lines (<see cref="DeviceFailures"/>). A crash with DXVK is not proved to
/// come from it; the owner's choice is to take it off anyway.
/// </para>
/// Never stops a start: every failure is a word in the start's log and the game plays with Windows' own Direct3D 9.
/// </summary>
internal static class GameDxvk
{
    internal sealed record Release(string Version, string Url, string FileName, long Size, string Sha256, string DllEntry, long DllSize, string DllSha256);

    internal static readonly Release Pinned = new("2.7.1",
        "https://github.com/doitsujin/dxvk/releases/download/v2.7.1/dxvk-2.7.1.tar.gz", "dxvk-2.7.1.tar.gz",
        10_310_666, "D85CE7C79F57ECD765AAA1B9E7007CB875E6FDE9F6D331DF799BCE73D513CE87",
        "dxvk-2.7.1/x32/d3d9.dll", 4_493_326, "00ECD422B3B12E9D3B309785F3F19431405389D80EB4A37018EBC63E2D87D900");

    /// <summary>SHA-256 of DXVK d3d9.dll files an earlier version of this tool put; such a file is replaced by <see cref="Pinned"/>.</summary>
    private static readonly string[] Earlier = [];

    internal const string DllName = "d3d9.dll";

    /// <summary>Beside the exe: "on &lt;UTC time it was put&gt;" or "off &lt;reason&gt;".</summary>
    internal const string StateFile = "amberline-dxvk.txt";

    /// <summary>Vulkan 1.3: DXVK 2.x's minimum.</summary>
    internal const uint VulkanWanted = (1u << 22) | (3u << 12);

    /// <summary>The exe's own r3dlog lines for a Direct3D device it could not make or keep (League of Legends.exe 1.0.0.150, its strings).</summary>
    internal static readonly string[] DeviceFailures =
    [
        "r3dRenderer::SetMode failed",
        "r3dRenderLayer::SetMode: Failed to create device",
        "r3dRenderLayer::SetMode: Failed to find any suitable mode",
        "r3dRenderLayer::SetMode: Device does not support pixel shader 2.0",
        "r3dRenderLayer::Resize: Unable to reset d3d device, aborting",
        "Direct3DCreate9(",
    ];

    /// <summary>Readies DXVK for the game in <paramref name="game"/> (the exe's folder). Returns what it did, for the start's log. The three
    /// optional arguments stand in for the Vulkan check, the download and the platform in the checks.</summary>
    internal static string Apply(string game, Func<string?>? vulkanCheck = null, Func<Release, string>? fetch = null, bool? windowsNotWine = null)
    {
        var dll = Path.Combine(game, DllName);
        var statePath = Path.Combine(game, StateFile);
        var ours = IsOurs(dll);
        if (!(windowsNotWine ?? (OperatingSystem.IsWindows() && !RunsOnWine())))
        {
            if (ours) File.Delete(dll);
            return "off (not Windows, or Wine: Proton picks its own Direct3D)";
        }
        var state = ReadState(statePath);
        if (state.Off is not null)
        {
            if (ours) File.Delete(dll);
            return $"off on this PC ({state.Off}); delete {StateFile} beside the game to try again";
        }
        if (ours && state.Since is DateTime since)
        {
            var failure = FailureSince(game, since);
            if (failure is not null)
            {
                File.Delete(dll);
                WriteState(statePath, "off " + failure);
                return $"taken off: {failure}";
            }
        }
        if (File.Exists(dll) && !ours && !IsEarlier(dll)) return "the game folder has its own d3d9.dll, left as it is";
        var problem = (vulkanCheck ?? CheckVulkan)();
        if (problem is not null)
        {
            if (ours) File.Delete(dll);
            return $"not used this start ({problem})";
        }
        if (ours) return $"on (DXVK {Pinned.Version}, since {state.Since?.ToString("u", CultureInfo.InvariantCulture) ?? "unknown"})";
        string archive;
        try { archive = (fetch ?? Fetch)(Pinned); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or HttpRequestException or InvalidDataException or
            TaskCanceledException)
        { return $"not used this start (download: {exception.Message})"; }
        var temporary = dll + ".amberline";
        Extract(archive, temporary);
        File.Move(temporary, dll, overwrite: true);
        WriteState(statePath, "on " + DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
        return $"on (DXVK {Pinned.Version} put beside the game)";
    }

    internal static bool IsOurs(string path) => Matches(path, Pinned.DllSize, Pinned.DllSha256);

    private static bool IsEarlier(string path) => File.Exists(path) && Earlier.Contains(Hash(path));

    internal static (string? Off, DateTime? Since) ReadState(string path)
    {
        if (!File.Exists(path)) return (null, null);
        var text = File.ReadAllText(path).Trim();
        if (text.StartsWith("off", StringComparison.Ordinal)) return (text.Length > 4 ? text[4..] : "no reason written", null);
        if (text.StartsWith("on ", StringComparison.Ordinal) &&
            DateTime.TryParse(text[3..], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var since))
            return (null, since.ToUniversalTime());
        return (null, null);
    }

    private static void WriteState(string path, string text)
    {
        File.WriteAllText(path + ".amberline", text + "\r\n");
        File.Move(path + ".amberline", path, overwrite: true);
    }

    /// <summary>The first sign, written after <paramref name="since"/>, that the game failed with DXVK; null when there is none.</summary>
    internal static string? FailureSince(string game, DateTime since)
    {
        foreach (var report in Directory.EnumerateFiles(game, "*_League of Legends.log"))
            if (File.GetLastWriteTimeUtc(report) > since)
                return $"the game crashed with it ({Path.GetFileName(report)})";
        var logs = Path.Combine(game, "Logs", "Game - R3d Logs");
        if (!Directory.Exists(logs)) return null;
        foreach (var log in Directory.EnumerateFiles(logs, "*_r3dlog.txt"))
        {
            if (File.GetLastWriteTimeUtc(log) <= since) continue;
            string text;
            try
            {
                using var stream = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream);
                text = reader.ReadToEnd();
            }
            catch (IOException) { continue; }
            foreach (var line in DeviceFailures)
                if (text.Contains(line, StringComparison.Ordinal))
                    return $"Direct3D failed with it (\"{line}\" in {Path.GetFileName(log)})";
        }
        return null;
    }

    private static void Extract(string archive, string target)
    {
        using var file = File.OpenRead(archive);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var tar = new TarReader(gzip);
        while (tar.GetNextEntry() is { } entry)
        {
            if (entry.Name != Pinned.DllEntry || entry.DataStream is null) continue;
            using (var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None)) entry.DataStream.CopyTo(output);
            if (Matches(target, Pinned.DllSize, Pinned.DllSha256)) return;
            File.Delete(target);
            throw new InvalidDataException($"{Pinned.DllEntry} is not the expected file (size or SHA-256 differs).");
        }
        throw new InvalidDataException($"{Pinned.FileName} has no {Pinned.DllEntry}.");
    }

    /// <summary>The release archive in the temporary folder, downloaded unless a copy with the pinned size and SHA-256 is already there.</summary>
    private static string Fetch(Release release)
    {
        var folder = Path.Combine(Path.GetTempPath(), "Amberline 150 dxvk");
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, release.FileName);
        if (Matches(target, release.Size, release.Sha256)) return target;
        var partial = target + ".part";
        using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(2) })
        using (var response = client.Send(new HttpRequestMessage(HttpMethod.Get, release.Url), HttpCompletionOption.ResponseHeadersRead))
        {
            response.EnsureSuccessStatusCode();
            using var body = response.Content.ReadAsStream();
            using var output = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None);
            var buffer = new byte[1 << 20];
            long done = 0;
            int read;
            while ((read = body.Read(buffer)) > 0)
            {
                output.Write(buffer, 0, read);
                done += read;
                if (done > release.Size) throw new InvalidDataException($"GitHub's answer is larger than {release.FileName}.");
            }
        }
        File.Move(partial, target, overwrite: true);
        if (Matches(target, release.Size, release.Sha256)) return target;
        File.Delete(target);
        throw new InvalidDataException($"{release.FileName} from GitHub is not the expected file (size or SHA-256 differs), so it was not used.");
    }

    private static bool Matches(string path, long size, string sha256) =>
        File.Exists(path) && new FileInfo(path).Length == size && Hash(path) == sha256;

    private static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    /// <summary>Wine's ntdll exports wine_get_version; Windows' does not.</summary>
    private static bool RunsOnWine()
    {
        var ntdll = GetModuleHandleW("ntdll.dll");
        return ntdll != IntPtr.Zero && GetProcAddress(ntdll, "wine_get_version") != IntPtr.Zero;
    }

    /// <summary>
    /// Null when this PC has a Vulkan device of 1.3 or later to run DXVK on, else why not. DXVK takes the best device (a discrete GPU before an
    /// integrated one), so that device is the one checked. Asked through Windows' Vulkan loader (<c>vulkan-1.dll</c>, installed with the GPU driver)
    /// from this 64-bit program; a device's version is the same for 32-bit programs.
    /// </summary>
    internal static string? CheckVulkan()
    {
        if (!NativeLibrary.TryLoad("vulkan-1.dll", out var loader)) return "no Vulkan driver (vulkan-1.dll)";
        try { return CheckVulkan(loader); }
        finally { NativeLibrary.Free(loader); }
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate int CreateInstance(ref VkInstanceCreateInfo info, IntPtr allocator, out IntPtr instance);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void DestroyInstance(IntPtr instance, IntPtr allocator);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate int EnumeratePhysicalDevices(IntPtr instance, ref uint count, [Out] IntPtr[]? devices);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void GetPhysicalDeviceProperties(IntPtr device, IntPtr properties);

    private static T Export<T>(IntPtr loader, string name) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(loader, name));

    private static string? CheckVulkan(IntPtr loader)
    {
        var create = Export<CreateInstance>(loader, "vkCreateInstance");
        var destroy = Export<DestroyInstance>(loader, "vkDestroyInstance");
        var enumerate = Export<EnumeratePhysicalDevices>(loader, "vkEnumeratePhysicalDevices");
        var properties = Export<GetPhysicalDeviceProperties>(loader, "vkGetPhysicalDeviceProperties");
        var name = Marshal.StringToHGlobalAnsi("Amberline 150");
        var application = Marshal.AllocHGlobal(Marshal.SizeOf<VkApplicationInfo>());
        // VkPhysicalDeviceProperties: apiVersion at 0, deviceType at 16, deviceName (256 chars) at 20; the whole structure is 824 bytes.
        var buffer = Marshal.AllocHGlobal(1024);
        try
        {
            Marshal.StructureToPtr(new VkApplicationInfo { SType = 0, ApplicationName = name, ApiVersion = 1u << 22 }, application, false);
            var info = new VkInstanceCreateInfo { SType = 1, ApplicationInfo = application };
            var result = create(ref info, IntPtr.Zero, out var instance);
            if (result != 0) return $"Vulkan did not start (vkCreateInstance {result})";
            try
            {
                uint count = 0;
                enumerate(instance, ref count, null);
                if (count == 0) return "no Vulkan device";
                var devices = new IntPtr[count];
                enumerate(instance, ref count, devices);
                (int Rank, uint Version, string Name) best = (-1, 0, "");
                for (var i = 0; i < count; i++)
                {
                    properties(devices[i], buffer);
                    var type = (uint)Marshal.ReadInt32(buffer, 16);
                    var rank = type switch { 2 => 3, 1 => 2, 3 => 1, _ => 0 }; // discrete, integrated, virtual, other (CPU)
                    if (rank > best.Rank) best = (rank, (uint)Marshal.ReadInt32(buffer), Marshal.PtrToStringAnsi(buffer + 20) ?? "");
                }
                if (best.Version >= VulkanWanted) return null;
                return $"{best.Name} has Vulkan {best.Version >> 22}.{(best.Version >> 12) & 0x3FF}, DXVK {Pinned.Version} needs 1.3";
            }
            finally { destroy(instance, IntPtr.Zero); }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
            Marshal.FreeHGlobal(application);
            Marshal.FreeHGlobal(name);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct VkApplicationInfo
    {
        public uint SType;
        public IntPtr Next;
        public IntPtr ApplicationName;
        public uint ApplicationVersion;
        public IntPtr EngineName;
        public uint EngineVersion;
        public uint ApiVersion;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct VkInstanceCreateInfo
    {
        public uint SType;
        public IntPtr Next;
        public uint Flags;
        public IntPtr ApplicationInfo;
        public uint EnabledLayerCount;
        public IntPtr EnabledLayerNames;
        public uint EnabledExtensionCount;
        public IntPtr EnabledExtensionNames;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandleW(string name);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true)]
    private static extern IntPtr GetProcAddress(IntPtr module, string name);
}
