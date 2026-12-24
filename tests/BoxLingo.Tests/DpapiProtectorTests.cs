using BoxLingo.Config;

namespace BoxLingo.Tests;

public class DpapiProtectorTests
{
    [Fact]
    public void Protect_Then_Unprotect_RoundTrip()
    {
        const string secret = "my-secret-key-123";
        var encrypted = DpapiProtector.Protect(secret);

        Assert.NotEqual(secret, encrypted);
        Assert.Equal(secret, DpapiProtector.Unprotect(encrypted));
    }

    [Fact]
    public void Protect_Empty_ReturnsEmpty()
    {
        Assert.Equal("", DpapiProtector.Protect(""));
        Assert.Equal("", DpapiProtector.Unprotect(""));
    }
}
