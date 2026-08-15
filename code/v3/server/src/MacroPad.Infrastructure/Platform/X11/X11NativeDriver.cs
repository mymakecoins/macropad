using System.Runtime.InteropServices;

namespace MacroPad.Infrastructure.Platform.X11;

public sealed class X11NativeDriver : IX11NativeDriver, IDisposable
{
    private IntPtr _display = IntPtr.Zero;

    public bool IsAvailable => GetDisplay() != IntPtr.Zero;

    private IntPtr GetDisplay()
    {
        if (_display == IntPtr.Zero)
        {
            try
            {
                _display = NativeMethods.XOpenDisplay(null);
            }
            catch
            {
                _display = IntPtr.Zero;
            }
        }

        return _display;
    }

    public uint KeysymFromKeyName(string keyName)
    {
        var display = GetDisplay();
        if (display == IntPtr.Zero) return 0;

        // Normalização de nomes comuns de teclas
        var mappedName = keyName.ToLowerInvariant() switch
        {
            "ctrl" or "control" => "Control_L",
            "alt" => "Alt_L",
            "shift" => "Shift_L",
            "super" or "meta" or "win" => "Super_L",
            "enter" or "return" => "Return",
            "space" => "space",
            "tab" => "Tab",
            "esc" or "escape" => "Escape",
            "backspace" => "BackSpace",
            "delete" or "del" => "Delete",
            _ => keyName
        };

        return (uint)NativeMethods.XStringToKeysym(mappedName);
    }

    public uint KeycodeFromKeysym(uint keysym)
    {
        var display = GetDisplay();
        if (display == IntPtr.Zero) return 0;
        return NativeMethods.XKeysymToKeycode(display, keysym);
    }

    public void PressKey(uint keycode)
    {
        var display = GetDisplay();
        if (display == IntPtr.Zero) throw new InvalidOperationException("X11 Display is unavailable.");

        NativeMethods.XTestFakeKeyEvent(display, keycode, true, 0);
    }

    public void ReleaseKey(uint keycode)
    {
        var display = GetDisplay();
        if (display == IntPtr.Zero) return;

        NativeMethods.XTestFakeKeyEvent(display, keycode, false, 0);
    }

    public void Flush()
    {
        var display = GetDisplay();
        if (display != IntPtr.Zero)
        {
            NativeMethods.XFlush(display);
        }
    }

    public void Dispose()
    {
        if (_display != IntPtr.Zero)
        {
            try
            {
                NativeMethods.XCloseDisplay(_display);
            }
            catch
            {
                // Ignorar erro no encerramento
            }
            _display = IntPtr.Zero;
        }
    }

    private static class NativeMethods
    {
        [DllImport("libX11.so.6", EntryPoint = "XOpenDisplay")]
        public static extern IntPtr XOpenDisplay(string? display_name);

        [DllImport("libX11.so.6", EntryPoint = "XCloseDisplay")]
        public static extern int XCloseDisplay(IntPtr display);

        [DllImport("libX11.so.6", EntryPoint = "XFlush")]
        public static extern int XFlush(IntPtr display);

        [DllImport("libX11.so.6", EntryPoint = "XStringToKeysym")]
        public static extern ulong XStringToKeysym(string string_name);

        [DllImport("libX11.so.6", EntryPoint = "XKeysymToKeycode")]
        public static extern byte XKeysymToKeycode(IntPtr display, ulong keysym);

        [DllImport("libXtst.so.6", EntryPoint = "XTestFakeKeyEvent")]
        public static extern int XTestFakeKeyEvent(IntPtr display, uint keycode, bool is_press, ulong delay);
    }
}
