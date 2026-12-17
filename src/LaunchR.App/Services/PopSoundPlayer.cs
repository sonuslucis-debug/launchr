using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace LaunchR.Services;

/// <summary>
/// Plays the short in-house bubble-"pop" WAV (Assets/pop.wav, embedded in the EXE) asynchronously
/// through winmm's PlaySound. Best effort: any failure is silent and never affects launching.
/// </summary>
public static class PopSoundPlayer
{
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndMemory = 0x0004;
    private const uint SndNoWait = 0x2000;

    private static readonly object Gate = new();
    private static GCHandle _pinnedWav;
    private static IntPtr _wavPointer;

    [DllImport("winmm.dll", EntryPoint = "PlaySoundW", CharSet = CharSet.Unicode)]
    private static extern bool PlaySound(IntPtr pszSound, IntPtr hmod, uint fdwSound);

    /// <summary>Starts (or restarts) the pop sound. Returns true if the OS accepted the request.</summary>
    public static bool Play()
    {
        try
        {
            var pointer = EnsurePinnedWav();
            if (pointer == IntPtr.Zero)
                return false;
            // SND_MEMORY needs the WAV bytes to stay valid while playing, hence the pinned buffer.
            return PlaySound(pointer, IntPtr.Zero, SndMemory | SndAsync | SndNoDefault | SndNoWait);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Stops the sound if it is still playing.</summary>
    public static void Stop()
    {
        try
        {
            PlaySound(IntPtr.Zero, IntPtr.Zero, 0);
        }
        catch
        {
            // Ignore audio teardown failures.
        }
    }

    private static IntPtr EnsurePinnedWav()
    {
        if (_wavPointer != IntPtr.Zero)
            return _wavPointer;

        lock (Gate)
        {
            if (_wavPointer != IntPtr.Zero)
                return _wavPointer;

            var bytes = LoadWavBytes();
            if (bytes is null || bytes.Length == 0)
                return IntPtr.Zero;

            _pinnedWav = GCHandle.Alloc(bytes, GCHandleType.Pinned);
            _wavPointer = _pinnedWav.AddrOfPinnedObject();
            return _wavPointer;
        }
    }

    private static byte[]? LoadWavBytes()
    {
        var assembly = typeof(PopSoundPlayer).Assembly;
        using var stream = FindResourceStream(assembly);
        if (stream is null)
            return null;

        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private static Stream? FindResourceStream(Assembly assembly)
    {
        var direct = assembly.GetManifestResourceStream("LaunchR.Assets.pop.wav");
        if (direct is not null)
            return direct;

        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (string.Equals(name, "pop.wav", StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith(".pop.wav", StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith("Assets.pop.wav", StringComparison.OrdinalIgnoreCase))
                return assembly.GetManifestResourceStream(name);
        }

        return null;
    }
}
