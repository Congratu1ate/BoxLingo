using BoxLingo.Translation;

namespace BoxLingo.Tests;

public class YoudaoTranslatorTests
{
    [Fact]
    public void ParseResponse_Success()
    {
        const string json = "{\"errorCode\":\"0\",\"query\":\"apple\",\"translation\":[\"苹果\"],\"l\":\"en2zh-CHS\"}";
        Assert.Equal("苹果", YoudaoTranslator.ParseResponse(json));
    }

    [Fact]
    public void ParseResponse_MultiResult_JoinsWithNewline()
    {
        const string json = "{\"errorCode\":\"0\",\"translation\":[\"甲\",\"乙\"]}";
        Assert.Equal("甲\n乙", YoudaoTranslator.ParseResponse(json));
    }

    [Fact]
    public void ParseResponse_ErrorCode_Throws()
    {
        const string json = "{\"errorCode\":\"101\",\"errorMessage\":\"appKey invalid\"}";
        var ex = Assert.Throws<InvalidOperationException>(() => YoudaoTranslator.ParseResponse(json));
        Assert.Contains("101", ex.Message);
    }

    [Theory]
    [InlineData("zh", "zh-CHS")]
    [InlineData("zh-CN", "zh-CHS")]
    [InlineData("en", "en")]
    [InlineData("ja", "ja")]
    public void ToYoudaoCode_Maps(string code, string expected)
    {
        Assert.Equal(expected, YoudaoTranslator.ToYoudaoCode(code));
    }
}
