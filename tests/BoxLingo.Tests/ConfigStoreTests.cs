using BoxLingo.Config;

namespace BoxLingo.Tests;

public class ConfigStoreTests
{
    [Fact]
    public void SaveThenLoad_RoundTrip()
    {
        var path = Path.Combine(Path.GetTempPath(), $"boxlingo_test_{Guid.NewGuid():N}.json");
        try
        {
            var config = new AppConfig { Hotkey = "Ctrl+Shift+D", AutoStart = true };
            ConfigStore.Save(path, config);

            var loaded = ConfigStore.Load(path);
            Assert.Equal("Ctrl+Shift+D", loaded.Hotkey);
            Assert.True(loaded.AutoStart);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        var path = Path.Combine(Path.GetTempPath(), $"boxlingo_missing_{Guid.NewGuid():N}.json");
        var loaded = ConfigStore.Load(path);
        Assert.Equal("Ctrl+Alt+T", loaded.Hotkey);
    }

    [Fact]
    public void Load_CorruptFile_FallsBackToDefaults()
    {
        var path = Path.Combine(Path.GetTempPath(), $"boxlingo_corrupt_{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, "{ this is not valid json ");
            var loaded = ConfigStore.Load(path);
            Assert.Equal("Ctrl+Alt+T", loaded.Hotkey);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Save_EncryptsApiKey()
    {
        var path = Path.Combine(Path.GetTempPath(), $"boxlingo_enc_{Guid.NewGuid():N}.json");
        try
        {
            var config = new AppConfig { TranslationApiKey = "secret123" };
            ConfigStore.Save(path, config);

            var raw = File.ReadAllText(path);
            Assert.DoesNotContain("secret123", raw);

            var loaded = ConfigStore.Load(path);
            Assert.Equal("secret123", loaded.TranslationApiKey);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
