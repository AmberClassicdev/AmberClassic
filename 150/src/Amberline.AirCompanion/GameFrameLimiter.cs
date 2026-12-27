using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (owner's ask of 27 December 2026: a steady frame rate, even if game files must change): two bytes of the 1.0.0.150 game's own frame
/// limiter, corrected in the memory of the game this tool has just started. <c>League of Legends.exe</c> on the disk stays Riot's, byte for byte.
/// <para>The limiter (0x79b2b0) waits until the frame has lasted as long as the player's <c>FrameCapType</c> asks. Two things make its rate jump:</para>
/// <list type="bullet">
/// <item>once a second it compares that length with the mean of the last frames, and takes the cap off for the next second when the mean is over it
/// (0x79b34e, <c>jae</c>). "Stable", "60 FPS" and "80 FPS" so go from one rate to another every second. The jump is now always taken.</item>
/// <item>it waits by <c>Sleep(5)</c> (0x79b3d4), so a frame ends up to 5 ms late. It now waits by <c>Sleep(1)</c>; the game already asks Windows for
/// a 1 ms clock (0x7ad1dd).</item>
/// </list>
/// The choice of the cap stays the player's. Bytes that are not the expected ones are left alone, and nothing here ever stops a start.
/// </summary>
internal static class GameFrameLimiter
{
    /// <param name="Address">The changed byte's address; the executable has no ASLR, so it is always at its image base, 0x400000.</param>
    /// <param name="Expected">The instructions from there, as Riot shipped them.</param>
    internal sealed record Patch(uint Address, byte[] Expected, byte Value);

    internal static readonly IReadOnlyList<Patch> Patches =
    [
        new(0x79B34E, [0x73, 0x04, 0xF3, 0x0F, 0x5C, 0xCA], 0xEB),       // jae +4; subss xmm1, xmm2  ->  jmp +4
        new(0x79B3D5, [0x05, 0xFF, 0xD6], 0x01),                         // push 5; call esi (Sleep)  ->  push 1
    ];

    /// <summary>Corrects the limiter of a game just started. Returns the words for the start's log.</summary>
    internal static string Apply(Process game)
    {
        if (!OperatingSystem.IsWindows()) return "frame limiter: Riot's (not Windows)";
        try
        {
            using var handle = OpenProcess(ProcessAccess, false, game.Id);
            if (handle.IsInvalid) throw new Win32Exception();
            if (FirstUnexpected((address, length) => Read(handle, address, length)) is { } other)
                return $"frame limiter: left as it is (other bytes at 0x{other.Address:x})";
            foreach (var patch in Patches) Write(handle, patch.Address, patch.Value);
            return "frame limiter: corrected in memory";
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or EntryPointNotFoundException)
        {
            return $"frame limiter: Riot's ({exception.Message})";
        }
    }

    /// <summary>The first patch whose place does not hold Riot's instructions, or null when all of them do.</summary>
    internal static Patch? FirstUnexpected(Func<uint, int, byte[]> read) =>
        Patches.FirstOrDefault(patch => !read(patch.Address, patch.Expected.Length).AsSpan().SequenceEqual(patch.Expected));

    private static byte[] Read(SafeHandle process, uint address, int length)
    {
        var bytes = new byte[length];
        if (!ReadProcessMemory(process, (nint)address, bytes, length, out var read) || read != length) throw new Win32Exception();
        return bytes;
    }

    private static void Write(SafeHandle process, uint address, byte value)
    {
        if (!VirtualProtectEx(process, (nint)address, 1, PageExecuteReadWrite, out var before)) throw new Win32Exception();
        var done = WriteProcessMemory(process, (nint)address, [value], 1, out var written) && written == 1;
        var error = Marshal.GetLastPInvokeError();
        VirtualProtectEx(process, (nint)address, 1, before, out _);
        if (!done) throw new Win32Exception(error);
        FlushInstructionCache(process, (nint)address, 1);
        if (Read(process, address, 1)[0] != value) throw new InvalidOperationException("the byte written does not read back");
    }

    private const uint ProcessAccess = 0x0008 | 0x0010 | 0x0020;   // VM_OPERATION, VM_READ, VM_WRITE
    private const uint PageExecuteReadWrite = 0x40;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern Microsoft.Win32.SafeHandles.SafeProcessHandle OpenProcess(uint access, bool inherit, int id);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadProcessMemory(SafeHandle process, nint address, byte[] buffer, nint size, out nint read);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteProcessMemory(SafeHandle process, nint address, byte[] buffer, nint size, out nint written);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool VirtualProtectEx(SafeHandle process, nint address, nint size, uint protection, out uint before);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FlushInstructionCache(SafeHandle process, nint address, nint size);
}
