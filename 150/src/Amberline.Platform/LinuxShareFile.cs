using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Amberline.Platform;

/// <summary>
/// NOT RETAIL: what <see cref="HostFileShare"/> asks of an open file on Linux, as <c>InstallLock</c> answers it on Windows: the path the handle
/// leads to, how many names the file has, which file it is, and whether only this account (or root) may change it. Read from the open handle, so a
/// file replaced after it was opened is not mistaken for the one that was checked.
/// </summary>
internal sealed record LinuxShareFile(string? FinalPath, uint Links, string Identity, bool Private)
{
    private const int AtEmptyPath = 0x1000;
    // STATX_TYPE | STATX_MODE | STATX_NLINK | STATX_UID | STATX_INO
    private const uint Wanted = 0x1 | 0x2 | 0x4 | 0x8 | 0x100;
    private const int GroupOrOtherWrite = 0x12; // 0022

    /// <summary>The kernel's <c>struct statx</c> (linux/stat.h): the same 256 bytes on every architecture.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct Statx
    {
        [FieldOffset(0)] public uint Mask;
        [FieldOffset(16)] public uint Links;
        [FieldOffset(20)] public uint Uid;
        [FieldOffset(28)] public ushort Mode;
        [FieldOffset(32)] public ulong Inode;
        [FieldOffset(136)] public uint DeviceMajor;
        [FieldOffset(140)] public uint DeviceMinor;
    }

    // glibc 2.28 or newer, which the server's natives need as well.
    [DllImport("libc", EntryPoint = "statx", SetLastError = true)]
    private static extern int StatxOf(SafeFileHandle file, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, uint mask, out Statx result);

    [DllImport("libc", EntryPoint = "geteuid")]
    private static extern uint EffectiveUser();

    /// <summary>What the open file is; an <see cref="IOException"/> when the system does not say, so the file is not shared.</summary>
    internal static LinuxShareFile Of(SafeFileHandle handle)
    {
        if (StatxOf(handle, "", AtEmptyPath, Wanted, out var file) != 0 || (file.Mask & Wanted) != Wanted)
            throw new IOException($"The file's owner and permissions cannot be read (error {Marshal.GetLastPInvokeError()}).");
        var path = new FileInfo($"/proc/self/fd/{handle.DangerousGetHandle()}").LinkTarget;
        return new(path, file.Links, $"{file.DeviceMajor}:{file.DeviceMinor}:{file.Inode}",
            (file.Uid == 0 || file.Uid == EffectiveUser()) && (file.Mode & GroupOrOtherWrite) == 0);
    }
}
