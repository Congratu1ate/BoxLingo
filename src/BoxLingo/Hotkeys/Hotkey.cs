using System.Text;

namespace BoxLingo.Hotkeys;

[Flags]
public enum HotkeyModifiers : uint
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Win = 8,
}

public readonly record struct Hotkey(HotkeyModifiers Modifiers, Keys Key)
{
    /// <summary>
    /// 解析形如 "Ctrl+Alt+T" 的快捷键字符串。
    /// 要求：至少一个修饰键（Ctrl/Alt/Shift/Win）+ 恰好一个主键。
    /// </summary>
    public static bool TryParse(string? text, out Hotkey hotkey)
    {
        hotkey = default;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return false;

        HotkeyModifiers modifiers = HotkeyModifiers.None;
        Keys? key = null;

        foreach (var part in parts)
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    modifiers |= HotkeyModifiers.Control;
                    continue;
                case "alt":
                    modifiers |= HotkeyModifiers.Alt;
                    continue;
                case "shift":
                    modifiers |= HotkeyModifiers.Shift;
                    continue;
                case "win":
                case "windows":
                case "super":
                    modifiers |= HotkeyModifiers.Win;
                    continue;
            }

            if (key is not null)
                return false; // 只允许一个主键
            if (!TryParseKey(part, out var parsedKey))
                return false;
            key = parsedKey;
        }

        if (key is null || modifiers == HotkeyModifiers.None)
            return false; // 必须有主键，且至少一个修饰键（避免裸键拦截整片输入）

        hotkey = new Hotkey(modifiers, key.Value);
        return true;
    }

    public override string ToString()
    {
        var sb = new StringBuilder();
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) sb.Append("Ctrl+");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) sb.Append("Alt+");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) sb.Append("Shift+");
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) sb.Append("Win+");
        sb.Append(FormatKey(Key));
        return sb.ToString();
    }

    private static bool TryParseKey(string text, out Keys key)
    {
        var name = text.Trim();
        if (name.Length == 1)
        {
            var c = char.ToUpperInvariant(name[0]);
            if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
            {
                key = (Keys)c;
                return true;
            }
        }

        var map = new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase)
        {
            ["space"] = Keys.Space,
            ["spacebar"] = Keys.Space,
            ["enter"] = Keys.Enter,
            ["return"] = Keys.Enter,
            ["tab"] = Keys.Tab,
            ["esc"] = Keys.Escape,
            ["escape"] = Keys.Escape,
            ["backspace"] = Keys.Back,
            ["delete"] = Keys.Delete,
            ["del"] = Keys.Delete,
            ["home"] = Keys.Home,
            ["end"] = Keys.End,
            ["pageup"] = Keys.PageUp,
            ["pagedown"] = Keys.PageDown,
            ["up"] = Keys.Up,
            ["down"] = Keys.Down,
            ["left"] = Keys.Left,
            ["right"] = Keys.Right,
            ["insert"] = Keys.Insert,
            ["printscreen"] = Keys.PrintScreen,
            ["pause"] = Keys.Pause,
        };

        if (map.TryGetValue(name, out key))
            return true;

        if (name.Length >= 2 && (name[0] == 'F' || name[0] == 'f') &&
            int.TryParse(name.AsSpan(1), out var fn) && fn is >= 1 and <= 24)
        {
            key = Keys.F1 + (fn - 1);
            return true;
        }

        key = default;
        return false;
    }

    private static string FormatKey(Keys key)
    {
        if (key >= Keys.A && key <= Keys.Z) return ((char)key).ToString();
        if (key >= Keys.D0 && key <= Keys.D9) return ((char)key).ToString();
        if (key >= Keys.F1 && key <= Keys.F24) return key.ToString();
        return key switch
        {
            Keys.Space => "Space",
            Keys.Enter => "Enter",
            Keys.Tab => "Tab",
            Keys.Escape => "Esc",
            _ => key.ToString(),
        };
    }
}
