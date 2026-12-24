namespace BoxLingo.Translation;

public interface ITranslator : IDisposable
{
    Task<string> TranslateAsync(string text, string from, string to, CancellationToken ct = default);
}
