using System.Windows.Forms;
using BoxLingo.Hotkeys;

namespace BoxLingo.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Alt+T", HotkeyModifiers.Control | HotkeyModifiers.Alt, Keys.T)]
    [InlineData("Ctrl+Shift+F5", HotkeyModifiers.Control | HotkeyModifiers.Shift, Keys.F5)]
    [InlineData("Alt+Space", HotkeyModifiers.Alt, Keys.Space)]
    [InlineData("Win+Shift+S", HotkeyModifiers.Win | HotkeyModifiers.Shift, Keys.S)]
    [InlineData("ctrl+alt+t", HotkeyModifiers.Control | HotkeyModifiers.Alt, Keys.T)]
    public void TryParse_Valid(string text, HotkeyModifiers mods, Keys key)
    {
        Assert.True(Hotkey.TryParse(text, out var h));
        Assert.Equal(mods, h.Modifiers);
        Assert.Equal(key, h.Key);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("T")]
    [InlineData("Ctrl+Alt")]
    [InlineData("Ctrl+Alt+T+X")]
    [InlineData("Ctrl+Foo")]
    public void TryParse_Invalid(string text)
    {
        Assert.False(Hotkey.TryParse(text, out _));
    }

    [Fact]
    public void RoundTrip_ToString()
    {
        Assert.True(Hotkey.TryParse("Ctrl+Alt+T", out var h));
        Assert.Equal("Ctrl+Alt+T", h.ToString());
    }
}
