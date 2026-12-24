using System.Text.Json;

namespace BoxLingo.Config;

public static class ConfigStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "BoxLingo",
        "config.json");

    public static AppConfig Load(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                var config = JsonSerializer.Deserialize<AppConfig>(json, Options) ?? new AppConfig();
                config.TranslationApiKey = DpapiProtector.Unprotect(config.TranslationApiKey);
                return config;
            }
        }
        catch
        {
            // 配置损坏或读取失败时回退到默认值，避免程序无法启动
        }

        return new AppConfig();
    }

    public static void Save(string path, AppConfig config)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var toSave = new AppConfig
        {
            Hotkey = config.Hotkey,
            AutoStart = config.AutoStart,
            SourceLanguage = config.SourceLanguage,
            TargetLanguage = config.TargetLanguage,
            TranslationProvider = config.TranslationProvider,
            TranslationAppId = config.TranslationAppId,
            TranslationApiKey = DpapiProtector.Protect(config.TranslationApiKey),
        };

        var json = JsonSerializer.Serialize(toSave, Options);
        File.WriteAllText(path, json);
    }
}
