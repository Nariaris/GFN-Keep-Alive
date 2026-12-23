using System.Runtime.InteropServices;
using GFNKeepAlive.Interop;

namespace GFNKeepAlive.Core;

internal sealed class ChimePlayer : IDisposable
{
    private readonly byte[] _onBytes;
    private readonly byte[] _offBytes;
    // Pin PCM buffers for the lifetime of the player since SND_ASYNC reads them off-thread.
    private GCHandle _onPin;
    private GCHandle _offPin;
    private bool _disposed;

    public ChimePlayer()
    {
        _onBytes = RenderTone([(523.25, 0.08), (783.99, 0.12)], 0.17);
        _offBytes = RenderTone([(783.99, 0.08), (523.25, 0.12)], 0.17);

        _onPin = GCHandle.Alloc(_onBytes, GCHandleType.Pinned);
        _offPin = GCHandle.Alloc(_offBytes, GCHandleType.Pinned);
    }

    public void PlayOn() => Play(_onPin);
    public void PlayOff() => Play(_offPin);

    private void Play(GCHandle pin)
    {
        if (_disposed || !pin.IsAllocated)
            return;

        _ = Win32.PlaySound(
            pin.AddrOfPinnedObject(),
            IntPtr.Zero,
            Win32.SND_MEMORY | Win32.SND_ASYNC | Win32.SND_NODEFAULT);
    }

    internal static byte[] RenderTone((double hz, double sec)[] notes, double gain)
    {
        const int rate = 44100;
        int samples = 0;
        foreach ((_, double sec) in notes)
            samples += (int)(rate * sec);

        int dataLen = samples * 2;
        using var ms = new MemoryStream(44 + dataLen);
        using var bw = new BinaryWriter(ms);

        bw.Write("RIFF"u8);
        bw.Write(36 + dataLen);
        bw.Write("WAVE"u8);
        bw.Write("fmt "u8);
        bw.Write(16);
        bw.Write((short)1);
        bw.Write((short)1);
        bw.Write(rate);
        bw.Write(rate * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write("data"u8);
        bw.Write(dataLen);

        foreach ((double hz, double sec) in notes)
        {
            int count = (int)(rate * sec);
            int attack = Math.Max(1, (int)(rate * 0.01));
            int release = Math.Max(1, (int)(rate * 0.035));

            for (int i = 0; i < count; i++)
            {
                double t = i / (double)rate;
                double env = i < attack
                    ? i / (double)attack
                    : i > count - release
                        ? Math.Max(0.0, (count - i) / (double)release)
                        : 1.0;

                double s = Math.Sin(2.0 * Math.PI * hz * t) * 0.85
                         + Math.Sin(4.0 * Math.PI * hz * t) * 0.15;

                bw.Write((short)Math.Clamp(s * env * gain * short.MaxValue, short.MinValue, short.MaxValue));
            }
        }

        return ms.ToArray();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _ = Win32.PlaySound(IntPtr.Zero, IntPtr.Zero, 0);

        if (_onPin.IsAllocated) _onPin.Free();
        if (_offPin.IsAllocated) _offPin.Free();
    }
}
