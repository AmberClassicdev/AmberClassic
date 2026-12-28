using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Amberline.AirCompanion;

/// <summary>The memory of a game this tool has just started, for <see cref="GameFrameLimiter"/> and <see cref="GameShopKeyboard"/>. Windows only.</summary>
internal sealed class GameMemory : IDisposable
{
    private readonly SafeHandle process;

    private GameMemory(SafeHandle process) => this.process = process;

    internal static GameMemory Open(Process game)
    {
        var handle = OpenProcess(ProcessAccess, false, game.Id);
        return handle.IsInvalid ? throw new Win32Exception() : new GameMemory(handle);
    }

    public void Dispose() => process.Dispose();

    internal byte[] Read(uint address, int length)
    {
        var bytes = new byte[length];
        if (!ReadProcessMemory(process, (nint)address, bytes, length, out var read) || read != length) throw new Win32Exception();
        return bytes;
    }

    internal void Write(uint address, byte[] bytes)
    {
        if (!VirtualProtectEx(process, (nint)address, bytes.Length, PageExecuteReadWrite, out var before)) throw new Win32Exception();
        var done = WriteProcessMemory(process, (nint)address, bytes, bytes.Length, out var written) && written == bytes.Length;
        var error = Marshal.GetLastPInvokeError();
        VirtualProtectEx(process, (nint)address, bytes.Length, before, out _);
        if (!done) throw new Win32Exception(error);
        FlushInstructionCache(process, (nint)address, bytes.Length);
        if (!Read(address, bytes.Length).AsSpan().SequenceEqual(bytes)) throw new InvalidOperationException("the bytes written do not read back");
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
