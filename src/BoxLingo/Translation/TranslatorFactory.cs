using BoxLingo.Config;

namespace BoxLingo.Translation;

public static class TranslatorFactory
{
    public static ITranslator? Create(AppConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.TranslationAppId) ||
            string.IsNullOrWhiteSpace(config.TranslationApiKey))
        {
            return null;
        }

        return new BaiduTranslator(config.TranslationAppId, config.TranslationApiKey);
    }
}
