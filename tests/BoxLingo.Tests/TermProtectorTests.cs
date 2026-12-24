using BoxLingo.Text;

namespace BoxLingo.Tests;

public class TermProtectorTests
{
    private static readonly TermProtector Protector = new();

    [Fact]
    public void ProtectAndRestore_CodeTokens()
    {
        const string text = "error CS0246: The name 'HttpClient' does not exist";
        var protectedText = Protector.Protect(text, out var terms);

        Assert.DoesNotContain("CS0246", protectedText);
        Assert.DoesNotContain("HttpClient", protectedText);
        Assert.Equal(text, TermProtector.Restore(protectedText, terms));
    }

    [Fact]
    public void ProtectAndRestore_Path()
    {
        const string text = @"Cannot open file C:\src\main.cs for reading";
        var protectedText = Protector.Protect(text, out var terms);

        Assert.DoesNotContain("main.cs", protectedText);
        Assert.Equal(text, TermProtector.Restore(protectedText, terms));
    }

    [Fact]
    public void ProtectAndRestore_SnakeCase()
    {
        const string text = "unknown variable user_name_2 referenced";
        var protectedText = Protector.Protect(text, out var terms);

        Assert.DoesNotContain("user_name_2", protectedText);
        Assert.Equal(text, TermProtector.Restore(protectedText, terms));
    }

    [Fact]
    public void Protect_PlainText_Unchanged()
    {
        const string text = "This is a simple sentence.";
        var protectedText = Protector.Protect(text, out var terms);

        Assert.Equal(text, protectedText);
        Assert.Empty(terms);
    }

    [Fact]
    public void Protect_UsesAsciiPlaceholder_PreservedByYoudao()
    {
        const string text = "error CS0246: The name 'HttpClient' does not exist";
        var protectedText = Protector.Protect(text, out _);

        Assert.Contains("[[BL0]]", protectedText);
        Assert.Contains("[[BL1]]", protectedText);
    }

    [Fact]
    public void Restore_AfterTranslationWithBrackets()
    {
        const string translated = "错误 [[BL0]]：名称“[[BL1]]”不存在";
        var terms = new[] { "CS0246", "HttpClient" };

        Assert.Equal("错误 CS0246：名称“HttpClient”不存在", TermProtector.Restore(translated, terms));
    }
}
