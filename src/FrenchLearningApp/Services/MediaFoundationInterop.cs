using System;
using System.Runtime.InteropServices;

namespace FrenchLearningApp.Services;

/// <summary>
/// Minimal, no-WMP Media Foundation surface used by AudioPlaybackService.
/// Interfaces and vtable order mirror mfmediaengine.h / mfobjects.h (Windows 8+).
/// </summary>
internal static class MediaFoundationInterop
{
    internal const uint MF_VERSION = 0x00020070;
    internal const uint MFSTARTUP_NOSOCKET = 0x00000001;

    internal const uint MF_MEDIA_ENGINE_AUDIOONLY = 0x00000001;

    internal const uint MF_MEDIA_ENGINE_EVENT_ERROR = 5;
    internal const uint MF_MEDIA_ENGINE_EVENT_PLAY = 8;
    internal const uint MF_MEDIA_ENGINE_EVENT_PAUSE = 9;
    internal const uint MF_MEDIA_ENGINE_EVENT_LOADEDMETADATA = 10;
    internal const uint MF_MEDIA_ENGINE_EVENT_LOADEDDATA = 11;
    internal const uint MF_MEDIA_ENGINE_EVENT_PLAYING = 13;
    internal const uint MF_MEDIA_ENGINE_EVENT_CANPLAY = 14;
    internal const uint MF_MEDIA_ENGINE_EVENT_CANPLAYTHROUGH = 15;
    internal const uint MF_MEDIA_ENGINE_EVENT_SEEKED = 17;
    internal const uint MF_MEDIA_ENGINE_EVENT_ENDED = 19;
    internal const uint MF_MEDIA_ENGINE_EVENT_DURATIONCHANGE = 21;

    internal static readonly Guid CLSID_MFMediaEngineClassFactory =
        new("B44392DA-499B-446B-A4CB-005FEAD0E6D5");

    internal static readonly Guid IID_IMFMediaEngineClassFactory =
        new("4D645ACE-26AA-4688-9BE1-DF3516990B93");

    internal static readonly Guid MF_MEDIA_ENGINE_CALLBACK = new("C60381B8-83A4-41F8-A3D0-DE05076849A9");

    [DllImport("mfplat.dll", ExactSpelling = true)]
    internal static extern int MFStartup(uint version, uint flags);

    [DllImport("mfplat.dll", ExactSpelling = true)]
    internal static extern int MFShutdown();

    [DllImport("mfplat.dll", ExactSpelling = true)]
    internal static extern int MFCreateAttributes(out IntPtr attributes, uint initialSize);

    [DllImport("ole32.dll", ExactSpelling = true)]
    internal static extern int CoCreateInstance(
        ref Guid classId, IntPtr outer, uint context, ref Guid interfaceId, out IntPtr instance);

    [ComImport, Guid("FEE7C112-E776-42B5-9BBF-0048524E2BD5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMFMediaEngineNotify
    {
        [PreserveSig]
        int EventNotify(uint mediaEvent, UIntPtr param1, uint param2);
    }

    [ComImport, Guid("2CD2D921-C447-44A7-A13C-4ADABFC247E3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMFAttributes
    {
        [PreserveSig] int GetItem(in Guid key, IntPtr value);
        [PreserveSig] int GetItemType(in Guid key, out int type);
        [PreserveSig] int CompareItem(in Guid key, IntPtr value, out int result);
        [PreserveSig] int Compare(IntPtr other, int matchType, out int result);
        [PreserveSig] int GetUINT32(in Guid key, out uint value);
        [PreserveSig] int GetUINT64(in Guid key, out ulong value);
        [PreserveSig] int GetDouble(in Guid key, out double value);
        [PreserveSig] int GetGUID(in Guid key, out Guid value);
        [PreserveSig] int GetStringLength(in Guid key, out int length);
        [PreserveSig] int GetString(in Guid key, IntPtr value, int bufferSize, out int length);
        [PreserveSig] int GetAllocatedString(in Guid key, out IntPtr value, out int length);
        [PreserveSig] int GetBlobSize(in Guid key, out int size);
        [PreserveSig] int GetBlob(in Guid key, IntPtr buffer, int bufferSize, out int size);
        [PreserveSig] int GetAllocatedBlob(in Guid key, out IntPtr buffer, out int size);
        [PreserveSig] int GetUnknown(in Guid key, in Guid interfaceId, out IntPtr value);
        [PreserveSig] int SetItem(in Guid key, IntPtr value);
        [PreserveSig] int DeleteItem(in Guid key);
        [PreserveSig] int DeleteAllItems();
        [PreserveSig] int SetUINT32(in Guid key, uint value);
        [PreserveSig] int SetUINT64(in Guid key, ulong value);
        [PreserveSig] int SetDouble(in Guid key, double value);
        [PreserveSig] int SetGUID(in Guid key, in Guid value);
        [PreserveSig] int SetString(in Guid key, [MarshalAs(UnmanagedType.LPWStr)] string value);
        [PreserveSig] int SetBlob(in Guid key, IntPtr buffer, int size);
        [PreserveSig] int SetUnknown(in Guid key, IntPtr value);
        [PreserveSig] int LockStore();
        [PreserveSig] int UnlockStore();
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetItemByIndex(int index, out Guid key, IntPtr value);
        [PreserveSig] int CopyAllItems(IntPtr destination);
    }

    [ComImport, Guid("4D645ACE-26AA-4688-9BE1-DF3516990B93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMFMediaEngineClassFactory
    {
        [PreserveSig] int CreateInstance(uint flags, IntPtr attributes, out IntPtr engine);
        [PreserveSig] int CreateTimeRange(out IntPtr range);
        [PreserveSig] int CreateError(out IntPtr error);
    }

    [ComImport, Guid("98A1B0BB-03EB-4935-AE7C-93C1FA0E1C93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMFMediaEngine
    {
        [PreserveSig] int GetError(out IntPtr error);
        [PreserveSig] int SetErrorCode(int error);
        [PreserveSig] int SetSourceElements(IntPtr elements);
        [PreserveSig] int SetSource([MarshalAs(UnmanagedType.BStr)] string url);
        [PreserveSig] int GetCurrentSource(out IntPtr url);
        [PreserveSig] ushort GetNetworkState();
        [PreserveSig] int GetPreload();
        [PreserveSig] int SetPreload(int preload);
        [PreserveSig] int GetBuffered(out IntPtr buffered);
        [PreserveSig] int Load();
        [PreserveSig] int CanPlayType([MarshalAs(UnmanagedType.BStr)] string type, out int answer);
        [PreserveSig] ushort GetReadyState();
        [PreserveSig] int IsSeeking();
        [PreserveSig] double GetCurrentTime();
        [PreserveSig] int SetCurrentTime(double time);
        [PreserveSig] double GetStartTime();
        [PreserveSig] double GetDuration();
        [PreserveSig] int IsPaused();
        [PreserveSig] double GetDefaultPlaybackRate();
        [PreserveSig] int SetDefaultPlaybackRate(double rate);
        [PreserveSig] double GetPlaybackRate();
        [PreserveSig] int SetPlaybackRate(double rate);
        [PreserveSig] int GetPlayed(out IntPtr played);
        [PreserveSig] int GetSeekable(out IntPtr seekable);
        [PreserveSig] int IsEnded();
        [PreserveSig] int GetAutoPlay();
        [PreserveSig] int SetAutoPlay(int autoplay);
        [PreserveSig] int GetLoop();
        [PreserveSig] int SetLoop(int loop);
        [PreserveSig] int Play();
        [PreserveSig] int Pause();
        [PreserveSig] int GetMuted();
        [PreserveSig] int SetMuted(int muted);
        [PreserveSig] double GetVolume();
        [PreserveSig] int SetVolume(double volume);
        [PreserveSig] int HasVideo();
        [PreserveSig] int HasAudio();
        [PreserveSig] int GetNativeVideoSize(out uint width, out uint height);
        [PreserveSig] int GetVideoAspectRatio(out uint width, out uint height);
        [PreserveSig] int Shutdown();
        [PreserveSig] int TransferVideoFrame(IntPtr surface, IntPtr source, IntPtr destination, IntPtr color);
        [PreserveSig] int OnVideoStreamTick(out long time);
    }
}
