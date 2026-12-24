using BoxLingo.Translation;

namespace BoxLingo.Tests;

public class BaiduSignTests
{
    [Fact]
    public void Compute_MatchesBaiduExample()
    {
        var sign = BaiduSign.Compute("2015063000000001", "apple", "1435660288", "12345678");
        Assert.Equal("f89f9594663708c1605f3d736d01d2d4", sign);
    }

    [Fact]
    public void Compute_Is32HexCharsLowercase()
    {
        var sign = BaiduSign.Compute("appid", "hello world", "salt", "secret");
        Assert.Matches("^[0-9a-f]{32}$", sign);
    }
}
