using BoxLingo.Native;

namespace BoxLingo.Hotkeys;

internal sealed class HotkeyManager : IDisposable
{
    private const int HotkeyId = 0x424C; // "BL"

    private readonly HotkeyWindow _window = new();
    private bool _registered;

    public event Action? Pressed;

    public HotkeyManager()
    {
        _window.HotkeyPressed += () => Pressed?.Invoke();
    }

    public bool Register(Hotkey hotkey)
    {
        Unregister();

        var modifiers = ToNativeModifiers(hotkey.Modifiers) | NativeMethods.MOD_NOREPEAT;
        var vk = (uint)hotkey.Key;

        _registered = NativeMethods.RegisterHotKey(_window.Handle, HotkeyId, modifiers, vk);
        return _registered;
    }

    /// <summary>探测某个快捷键组合当前是否空闲（不影响已注册的快捷键）。</summary>
    public bool IsAvailable(Hotkey hotkey)
    {
        const int probeId = 0xFFFF;
        var modifiers = ToNativeModifiers(hotkey.Modifiers) | NativeMethods.MOD_NOREPEAT;
        var vk = (uint)hotkey.Key;

        var ok = NativeMethods.RegisterHotKey(_window.Handle, probeId, modifiers, vk);
        if (ok)
            NativeMethods.UnregisterHotKey(_window.Handle, probeId);
        return ok;
    }

    public void Unregister()
    {
        if (_registered)
        {
            NativeMethods.UnregisterHotKey(_window.Handle, HotkeyId);
            _registered = false;
        }
    }

    public void Dispose()
    {
        Unregister();
        _window.DestroyHandle();
    }

    private static uint ToNativeModifiers(HotkeyModifiers modifiers)
    {
        uint result = 0;
        if (modifiers.HasFlag(HotkeyModifiers.Alt)) result |= NativeMethods.MOD_ALT;
        if (modifiers.HasFlag(HotkeyModifiers.Control)) result |= NativeMethods.MOD_CONTROL;
        if (modifiers.HasFlag(HotkeyModifiers.Shift)) result |= NativeMethods.MOD_SHIFT;
        if (modifiers.HasFlag(HotkeyModifiers.Win)) result |= NativeMethods.MOD_WIN;
        return result;
    }

    private sealed class HotkeyWindow : NativeWindow
    {
        public event Action? HotkeyPressed;

        public HotkeyWindow()
        {
            CreateHandle(new CreateParams());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
                HotkeyPressed?.Invoke();
            base.WndProc(ref m);
        }
    }
}
