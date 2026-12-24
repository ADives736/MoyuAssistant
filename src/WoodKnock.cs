using System;
using System.IO;
using System.Runtime.InteropServices;

sealed class WoodKnock : IDisposable
{
    const int SampleRate = 22050;
    const uint Async = 0x0001;
    const uint NoDefault = 0x0002;
    const uint Memory = 0x0004;

    // WinMM reads the buffer after PlaySound returns. Keep the single shared clip
    // pinned for the process lifetime so closing a window cannot invalidate it.
    static readonly GCHandle Wave = GCHandle.Alloc(CreateWave(), GCHandleType.Pinned);

    bool disposed;

    [DllImport("winmm.dll", EntryPoint = "PlaySoundW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool PlaySound(IntPtr sound, IntPtr module, uint flags);

    public WoodKnock()
    {
    }

    public void Play()
    {
        if (!disposed)
            PlaySound(Wave.AddrOfPinnedObject(), IntPtr.Zero, Async | NoDefault | Memory);
    }

    public void Dispose()
    {
        disposed = true;
    }

    static byte[] CreateWave()
    {
        const int SampleCount = SampleRate * 145 / 1000;
        const int BytesPerSample = 2;
        using (var stream = new MemoryStream(44 + SampleCount * BytesPerSample))
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write(0x46464952); // RIFF
            writer.Write(36 + SampleCount * BytesPerSample);
            writer.Write(0x45564157); // WAVE
            writer.Write(0x20746D66); // fmt
            writer.Write(16);
            writer.Write((short)1); // PCM
            writer.Write((short)1); // mono
            writer.Write(SampleRate);
            writer.Write(SampleRate * BytesPerSample);
            writer.Write((short)BytesPerSample);
            writer.Write((short)16);
            writer.Write(0x61746164); // data
            writer.Write(SampleCount * BytesPerSample);

            const double Cycle = 2 * Math.PI;
            var noise = new Random(71);
            double softenedNoise = 0;
            for (int i = 0; i < SampleCount; i++)
            {
                double time = (double)i / SampleRate;
                double attack = Math.Min(1, time / .0018);
                double release = Math.Min(1, (SampleCount - 1 - i) / (.018 * SampleRate));
                double body = .74 * Math.Sin(Cycle * 385 * time) * Math.Exp(-time / .026);
                double shell = .34 * Math.Sin(Cycle * 697 * time) * Math.Exp(-time / .016);
                double rim = .14 * Math.Sin(Cycle * 1123 * time) * Math.Exp(-time / .008);
                softenedNoise += .38 * (2 * noise.NextDouble() - 1 - softenedNoise);
                double impact = .19 * softenedNoise * Math.Exp(-time / .005);
                writer.Write((short)(9500 * attack * release * (body + shell + rim + impact)));
            }

            writer.Flush();
            return stream.ToArray();
        }
    }
}
