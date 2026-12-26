using BoxLingo.Capture;
using BoxLingo.Config;
using BoxLingo.Hotkeys;
using BoxLingo.Ocr;
using BoxLingo.Platform;
using BoxLingo.Settings;
using BoxLingo.Text;
using BoxLingo.Translation;

namespace BoxLingo.App;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly AppConfig _config;
    private readonly HotkeyManager _hotkeyManager = new();
    private readonly NotifyIcon _trayIcon;
    private ITranslator? _translator;
    private ToolStripMenuItem? _captureMenuItem;
    private bool _isCapturing;

    public TrayApplicationContext(AppConfig config)
    {
        _config = config;
        _translator = TranslatorFactory.Create(config);
        _trayIcon = BuildTrayIcon();
        _hotkeyManager.Pressed += TriggerCapture;
        var registered = RegisterHotkey();
        CheckOcrAvailability();

        if (registered)
        {
            _trayIcon.ShowBalloonTip(3000, "框译",
                $"已启动，按 {_config.Hotkey} 开始截屏；右键托盘图标可进入设置。", ToolTipIcon.Info);
        }
    }

    private NotifyIcon BuildTrayIcon()
    {
        var menu = new BrandContextMenu();
        _captureMenuItem = menu.AddAction("截屏翻译", _config.Hotkey, TrayIcons.Screenshot, TriggerCapture);
        menu.AddAction("设置", null, TrayIcons.Settings, ShowSettings);
        menu.Items.Add(new ToolStripSeparator());
        menu.AddAction("退出", null, TrayIcons.Exit, ExitThread);

        var icon = new NotifyIcon
        {
            Icon = AppIcon.Shared,
            Text = "框译（BoxLingo）",
            ContextMenuStrip = menu,
            Visible = true,
        };
        icon.DoubleClick += (_, _) => TriggerCapture();
        return icon;
    }

    private bool RegisterHotkey()
    {
        if (!Hotkey.TryParse(_config.Hotkey, out var hotkey))
            hotkey = new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt, Keys.T);

        if (_hotkeyManager.Register(hotkey))
            return true;

        _trayIcon.ShowBalloonTip(4000, "框译",
            $"全局快捷键 {hotkey} 注册失败，可能已被其它程序占用。请右键托盘图标 → 设置 中更换。",
            ToolTipIcon.Warning);
        return false;
    }

    private void CheckOcrAvailability()
    {
        var available = OcrService.GetAvailableLanguages();
        if (available.Count == 0 ||
            !available.Any(l => l.StartsWith(_config.SourceLanguage, StringComparison.OrdinalIgnoreCase)))
        {
            _trayIcon.ShowBalloonTip(5000, "框译",
                $"未检测到 {_config.SourceLanguage} 的 OCR 语言包，识别可能失败。请在“设置 → 时间和语言”中安装。",
                ToolTipIcon.Warning);
        }
    }

    private async void TriggerCapture() => await CaptureAsync();

    private async Task CaptureAsync()
    {
        if (_isCapturing)
            return;

        _isCapturing = true;
        try
        {
            // 1. 截全屏 → 框选 → 裁剪
            var virtualScreen = SystemInformation.VirtualScreen;
            using var fullScreen = CaptureService.Capture(virtualScreen);

            // 点「翻译」时由遮罩回调：OCR → 翻译 → 返回译文；遮罩保持打开，可继续调整选区或再次翻译
            using var overlay = new SelectionOverlay(fullScreen, TranslateRegionAsync);
            overlay.ShowDialog();

            // 点「钉住」时遮罩已把带批注的截图交出来，等对话框关闭后再显示钉在桌面上的窗口
            if (overlay.PinnedBitmap is not null)
            {
                var pin = new PinnedImageForm(overlay.PinnedBitmap, overlay.SelectedRegion);
                pin.Show();
            }
        }
        catch (Exception ex)
        {
            _trayIcon.ShowBalloonTip(5000, "框译", $"处理失败：{ex.Message}", ToolTipIcon.Error);
        }
        finally
        {
            _isCapturing = false;
        }
    }

    private async Task<string> TranslateAsync(string cleaned)
    {
        if (_translator is null)
            return "（未配置翻译密钥，仅显示识别原文。）";

        try
        {
            var protector = new TermProtector();
            var protectedText = protector.Protect(cleaned, out var terms);
            var translated = await _translator.TranslateAsync(protectedText, _config.SourceLanguage, _config.TargetLanguage);
            return TermProtector.Restore(translated, terms);
        }
        catch (Exception ex)
        {
            return $"（翻译失败：{ex.Message}）";
        }
    }

    private async Task<string> TranslateRegionAsync(Bitmap bitmap)
    {
        var original = await OcrService.RecognizeAsync(bitmap, _config.SourceLanguage);
        var cleaned = TextCleaner.Clean(original);
        if (cleaned.Length == 0)
            return "未识别到文字。";

        var translated = await TranslateAsync(cleaned);

        // 译文之后附上 OCR 识别得到的原文，方便对照
        return $"{translated}\n\n———— 原文 ————\n{cleaned}";
    }

    private void ShowSettings()
    {
        var previousHotkey = _config.Hotkey;
        using var form = new SettingsForm(_config, h => _hotkeyManager.IsAvailable(h));
        if (form.ShowDialog() != DialogResult.OK)
            return;

        ConfigStore.Save(ConfigStore.DefaultPath, _config);
        var registered = RegisterHotkey();
        if (!registered)
        {
            // 新快捷键注册失败时回滚，避免把原本可用的快捷键弄丢
            _config.Hotkey = previousHotkey;
            ConfigStore.Save(ConfigStore.DefaultPath, _config);
            RegisterHotkey();
            _trayIcon.ShowBalloonTip(4000, "框译", $"新快捷键注册失败，已恢复为 {previousHotkey}。", ToolTipIcon.Warning);
        }

        if (_captureMenuItem is not null)
            _captureMenuItem.ShortcutKeyDisplayString = _config.Hotkey;

        _translator?.Dispose();
        _translator = TranslatorFactory.Create(_config);
        AutoStart.SetEnabled(_config.AutoStart);

        if (registered)
            _trayIcon.ShowBalloonTip(3000, "框译", $"设置已保存，当前快捷键：{_config.Hotkey}", ToolTipIcon.Info);
    }

    protected override void ExitThreadCore()
    {
        _hotkeyManager.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();

        _translator?.Dispose();

        base.ExitThreadCore();
    }
}
