namespace BoxLingo.App;

/// <summary>应用图标：来自内嵌的 BoxLingo.ico（含 16~256 多尺寸）。</summary>
internal static class AppIcon
{
    private const string ResourceName = "BoxLingo.Assets.BoxLingo.ico";

    private static Icon? _shared;

    public static Icon Shared => _shared ??= Load();

    private static Icon Load()
    {
        var stream = typeof(AppIcon).Assembly.GetManifestResourceStream(ResourceName);
        if (stream is null)
            return SystemIcons.Application;

        using (stream)
            return new Icon(stream);
    }
}
