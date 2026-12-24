using BoxLingo.Text;

namespace BoxLingo.Tests;

public class TextCleanerTests
{
    [Fact]
    public void Clean_NormalizesWhitespace()
    {
        Assert.Equal("a b\nc d", TextCleaner.Clean("  a   b \r\n\r\n  c\t d  "));
    }

    [Fact]
    public void Clean_Empty_ReturnsEmpty()
    {
        Assert.Equal("", TextCleaner.Clean(""));
        Assert.Equal("", TextCleaner.Clean("   \n \t "));
    }
}
