using BoxLingo.Translation;

namespace BoxLingo.Tests;

public class BaiduTranslatorTests
{
    [Fact]
    public void ParseResponse_SingleResult()
    {
        const string json = "{\"from\":\"en\",\"to\":\"zh\",\"trans_result\":[{\"src\":\"apple\",\"dst\":\"苹果\"}]}";
        Assert.Equal("苹果", BaiduTranslator.ParseResponse(json));
    }

    [Fact]
    public void ParseResponse_MultiResult_JoinsWithNewline()
    {
        const string json = "{\"trans_result\":[{\"src\":\"a\",\"dst\":\"甲\"},{\"src\":\"b\",\"dst\":\"乙\"}]}";
        Assert.Equal("甲\n乙", BaiduTranslator.ParseResponse(json));
    }

    [Fact]
    public void ParseResponse_ErrorCode_Throws()
    {
        const string json = "{\"error_code\":\"52003\",\"error_msg\":\"UNAUTHORIZED USER\"}";
        var ex = Assert.Throws<InvalidOperationException>(() => BaiduTranslator.ParseResponse(json));
        Assert.Contains("52003", ex.Message);
    }
}
