using BoxLingo.Translation;

namespace BoxLingo.Tests;

public class YoudaoSignTests
{
    [Theory]
    [InlineData("hello world", "hello world")]
    [InlineData("01234567890123456789", "01234567890123456789")]
    [InlineData("012345678901234567890123456789", "0123456789300123456789")]
    public void Truncate_Rules(string input, string expected)
    {
        Assert.Equal(expected, YoudaoSign.Truncate(input));
    }

    [Fact]
    public void Compute_MatchesExpected()
    {
        var sign = YoudaoSign.Compute("testAppKey", "hello world", "12345", "1700000000", "testSecret");
        Assert.Equal("6abbbf1ee5d4ddd5cbec306b46e42b5e7656c4a6c9097bfb3c2e0192b2fed5d4", sign);
    }

    [Fact]
    public void Compute_TruncatesLongQuery()
    {
        var sign = YoudaoSign.Compute("testAppKey", "012345678901234567890123456789", "12345", "1700000000", "testSecret");
        Assert.Equal("f07a774e27fd0512829fecd295853c64bcf100f578f58738f005503db39b60c0", sign);
    }

    [Fact]
    public void Compute_Is64HexLowercase()
    {
        var sign = YoudaoSign.Compute("k", "q", "s", "c", "sec");
        Assert.Matches("^[0-9a-f]{64}$", sign);
    }
}
