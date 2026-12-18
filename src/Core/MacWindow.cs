using System.Runtime.InteropServices;
using Raylib_cs;

namespace Driftwood;

/// <summary>The few things we ask macOS for directly, through the Objective-C runtime.</summary>
static class MacWindow
{
    const string Objc = "/usr/lib/libobjc.A.dylib";
    [DllImport(Objc)] static extern IntPtr sel_registerName(string name);
    [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern void Send(IntPtr target, IntPtr sel, IntPtr arg);
    [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern ulong SendULong(IntPtr target, IntPtr sel);

    const ulong FullScreenMask = 1UL << 14;     // NSWindowStyleMaskFullScreen

    static unsafe IntPtr Window => OperatingSystem.IsMacOS() ? (IntPtr)Raylib.GetWindowHandle() : IntPtr.Zero;   // the NSWindow

    /// <summary>The same as clicking the green button: the game gets its own Space and the display keeps its resolution.</summary>
    public static void ToggleFullscreen()
    {
        var w = Window;
        if (w != IntPtr.Zero) Send(w, sel_registerName("toggleFullScreen:"), IntPtr.Zero);
    }

    public static bool IsFullscreen()
    {
        var w = Window;
        return w != IntPtr.Zero && (SendULong(w, sel_registerName("styleMask")) & FullScreenMask) != 0;
    }
}
