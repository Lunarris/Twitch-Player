using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace TwitchAudio;

internal sealed class Mpv : IDisposable
{
    public const string FileName = "libmpv-2.dll";

    private const int EventNone = 0;
    private const int EventEndFile = 7;
    private const int EndReasonEof = 0;
    private const int EndReasonError = 4;

    [StructLayout(LayoutKind.Sequential)]
    private struct Event
    {
        public int Id;
        public int Error;
        public ulong ReplyUserdata;
        public IntPtr Data;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr CreateFn();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int HandleFn(IntPtr handle);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void DestroyFn(IntPtr handle);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SetOptionFn(
        IntPtr handle,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string name,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int CommandFn(IntPtr handle, ulong replyUserdata, [In] IntPtr[] args);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr WaitEventFn(IntPtr handle, double timeout);

    private readonly IntPtr library;
    private readonly IntPtr handle;
    private readonly DestroyFn destroy;
    private readonly CommandFn command;
    private readonly WaitEventFn waitEvent;

    public Mpv(string directory)
    {
        library = NativeLibrary.Load(Path.Combine(directory, FileName));
        try
        {
            destroy = Export<DestroyFn>("mpv_terminate_destroy");
            command = Export<CommandFn>("mpv_command_async");
            waitEvent = Export<WaitEventFn>("mpv_wait_event");
            var setOption = Export<SetOptionFn>("mpv_set_option_string");
            var initialize = Export<HandleFn>("mpv_initialize");

            handle = Export<CreateFn>("mpv_create")();
            if (handle == IntPtr.Zero)
                throw new InvalidOperationException("mpv_create failed");

            Check(setOption(handle, "vid", "no"), "vid");
            Check(setOption(handle, "vo", "null"), "vo");
            Check(initialize(handle), "initialize");
        }
        catch
        {
            if (handle != IntPtr.Zero)
                destroy!(handle);
            NativeLibrary.Free(library);
            throw;
        }
    }

    public void Load(string url) => Command("loadfile", url);

    public void Stop() => Command("stop");

    public void SetVolume(int volume) => Command("set", "volume", volume.ToString(CultureInfo.InvariantCulture));

    public bool DrainEnded()
    {
        var ended = false;
        while (true)
        {
            var mpvEvent = Marshal.PtrToStructure<Event>(waitEvent(handle, 0));
            if (mpvEvent.Id == EventNone)
                return ended;

            if (mpvEvent.Id == EventEndFile && Marshal.ReadInt32(mpvEvent.Data) is (EndReasonEof or EndReasonError))
                ended = true;
        }
    }

    public void Dispose()
    {
        destroy(handle);
        NativeLibrary.Free(library);
    }

    private void Command(params string[] args)
    {
        var pointers = new IntPtr[args.Length + 1];
        try
        {
            for (var i = 0; i < args.Length; i++)
                pointers[i] = Marshal.StringToCoTaskMemUTF8(args[i]);

            Check(command(handle, 0, pointers), args[0]);
        }
        finally
        {
            foreach (var pointer in pointers)
                Marshal.FreeCoTaskMem(pointer);
        }
    }

    private T Export<T>(string name) where T : Delegate
        => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(library, name));

    private static void Check(int result, string action)
    {
        if (result < 0)
            throw new InvalidOperationException($"mpv {action} failed with code {result}");
    }
}
