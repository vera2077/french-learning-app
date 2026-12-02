using System;
using System.Runtime.InteropServices;

namespace FrenchLearningApp.Services;

/// <summary>Minimal winmm waveIn PCM capture surface (no WMP, no network).</summary>
internal static class WaveInterop
{
    internal const uint MMSYSERR_NOERROR = 0;
    internal const uint CALLBACK_FUNCTION = 0x00030000;
    internal const uint WAVE_FORMAT_PCM = 1;
    internal const uint WIM_DATA = 0x03C0;

    internal delegate void WaveInProc(IntPtr device, uint message, IntPtr instance, IntPtr param1, IntPtr param2);

    [StructLayout(LayoutKind.Sequential)]
    internal struct WAVEFORMATEX
    {
        public ushort FormatTag;
        public ushort Channels;
        public uint SamplesPerSecond;
        public uint AverageBytesPerSecond;
        public ushort BlockAlign;
        public ushort BitsPerSample;
        public ushort Size;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct WAVEHDR
    {
        public IntPtr Data;
        public uint BufferLength;
        public uint BytesRecorded;
        public IntPtr User;
        public uint Flags;
        public uint Loops;
        public IntPtr Next;
        public IntPtr Reserved;
    }

    [DllImport("winmm.dll", ExactSpelling = true)]
    internal static extern uint waveInGetNumDevs();

    [DllImport("winmm.dll", ExactSpelling = true)]
    internal static extern uint waveInOpen(out IntPtr device, uint deviceId, ref WAVEFORMATEX format,
        WaveInProc callback, IntPtr instance, uint flags);

    [DllImport("winmm.dll", ExactSpelling = true)]
    internal static extern uint waveInClose(IntPtr device);

    [DllImport("winmm.dll", ExactSpelling = true)]
    internal static extern uint waveInPrepareHeader(IntPtr device, IntPtr header, uint size);

    [DllImport("winmm.dll", ExactSpelling = true)]
    internal static extern uint waveInUnprepareHeader(IntPtr device, IntPtr header, uint size);

    [DllImport("winmm.dll", ExactSpelling = true)]
    internal static extern uint waveInAddBuffer(IntPtr device, IntPtr header, uint size);

    [DllImport("winmm.dll", ExactSpelling = true)]
    internal static extern uint waveInStart(IntPtr device);

    [DllImport("winmm.dll", ExactSpelling = true)]
    internal static extern uint waveInStop(IntPtr device);

    [DllImport("winmm.dll", ExactSpelling = true)]
    internal static extern uint waveInReset(IntPtr device);

    internal static string Describe(uint result)
    {
        var text = new char[256];
        var length = waveInGetErrorText(result, text, (uint)text.Length);
        return length == MMSYSERR_NOERROR ? new string(text).TrimEnd('\0') : $"MMRESULT 0x{result:X8}";
    }

    [DllImport("winmm.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint waveInGetErrorText(uint error, char[] text, uint size);
}
