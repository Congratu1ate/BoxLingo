using BoxLingo.App;

namespace BoxLingo.Capture;

/// <summary>
/// 框选完成后的小提示：截图已写入剪贴板，由用户选择是否翻译（Enter 翻译 / Esc 仅截图）。
/// </summary>
public sealed class CapturePromptForm : Form
{
    public CapturePromptForm(Rectangle selectedScreenRegion, bool copied)
    {
        Icon = AppIcon.Shared;
        Text = "框译 · 截图已复制";
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;
        ClientSize = new Size(380, 108);

        var message = new Label
        {
            Text = copied
                ? "截图已复制到剪贴板，可直接粘贴。要翻译这段文字吗？"
                : "截图已生成，但写入剪贴板失败。要翻译这段文字吗？",
            AutoSize = true,
            Location = new Point(16, 14),
        };

        var translate = new Button { Text = "翻译 (Enter)", AutoSize = true };
        translate.Click += (_, _) =>
        {
            DialogResult = DialogResult.OK;
            Close();
        };

        var skip = new Button { Text = "仅截图 (Esc)", AutoSize = true };
        skip.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        AcceptButton = translate;
        CancelButton = skip;

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Location = new Point(16, 54),
        };
        buttons.Controls.Add(translate);
        buttons.Controls.Add(skip);

        Controls.Add(message);
        Controls.Add(buttons);

        PositionNear(selectedScreenRegion);
    }

    private void PositionNear(Rectangle selectedScreenRegion)
    {
        var area = Screen.FromRectangle(selectedScreenRegion).WorkingArea;
        var x = Math.Min(selectedScreenRegion.Right - Width, area.Right - Width);
        var y = selectedScreenRegion.Bottom + 8;
        if (y + Height > area.Bottom)
            y = selectedScreenRegion.Top - Height - 8;

        x = Math.Max(area.Left, x);
        y = Math.Max(area.Top, Math.Min(y, area.Bottom - Height));
        Location = new Point(x, y);
    }
}
