using BoxLingo.Capture;
using BoxLingo.Config;
using BoxLingo.Hotkeys;

namespace BoxLingo.App;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly AppConfig _config;
    private readonly HotkeyManager _hotkeyManager = new();
    private readonly NotifyIcon _trayIcon;
    private bool _isCapturing;

    public TrayApplicationContext(AppConfig config)
    {
        _config = config;
        _trayIcon = BuildTrayIcon();
        _hotkeyManager.Pressed += OnHotkeyPressed;
        RegisterHotkey();
    }

    private NotifyIcon BuildTrayIcon()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("截屏翻译", null, (_, _) => Capture());
        menu.Items.Add("设置", null, (_, _) => ShowSettingsStub());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => ExitThread());

        var icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "框译（BoxLingo）",
            ContextMenuStrip = menu,
            Visible = true,
        };
        icon.DoubleClick += (_, _) => Capture();
        return icon;
    }

    private void RegisterHotkey()
    {
        if (!Hotkey.TryParse(_config.Hotkey, out var hotkey))
            hotkey = new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt, Keys.T);

        if (!_hotkeyManager.Register(hotkey))
        {
            _trayIcon.ShowBalloonTip(4000, "框译", "全局快捷键注册失败，可能已被其它程序占用。", ToolTipIcon.Warning);
        }
    }

    private void OnHotkeyPressed() => Capture();

    private void Capture()
    {
        if (_isCapturing)
            return;

        _isCapturing = true;
        try
        {
            // 先抓全屏，再让用户框选，最后从全屏图裁剪，避免遮罩层被拍进结果
            var virtualScreen = SystemInformation.VirtualScreen;
            using var fullScreen = CaptureService.Capture(virtualScreen);

            using var overlay = new SelectionOverlay();
            if (overlay.ShowDialog() != DialogResult.OK || !overlay.HasSelection)
                return;

            using var region = CaptureService.Crop(fullScreen, overlay.SelectedRegion, virtualScreen.Location);
            ShowPreview(region);
        }
        catch (Exception ex)
        {
            _trayIcon.ShowBalloonTip(4000, "框译", $"截图失败：{ex.Message}", ToolTipIcon.Error);
        }
        finally
        {
            _isCapturing = false;
        }
    }

    private static void ShowPreview(Bitmap bitmap)
    {
        using var form = new PreviewForm(bitmap);
        form.ShowDialog();
    }

    private void ShowSettingsStub()
    {
        _trayIcon.ShowBalloonTip(3000, "框译", "设置界面将在后续版本提供。", ToolTipIcon.Info);
    }

    protected override void ExitThreadCore()
    {
        _hotkeyManager.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        base.ExitThreadCore();
    }
}
