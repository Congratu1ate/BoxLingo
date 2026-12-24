using BoxLingo.App;

namespace BoxLingo.Result;

/// <summary>
/// 悬浮结果窗：显示原文与译文，支持一键复制；不抢占焦点，Esc 关闭。
/// </summary>
public sealed class ResultForm : Form
{
    public ResultForm(string originalText, string translatedText)
    {
        Icon = AppIcon.Shared;
        Text = "框译 · 翻译结果";
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        TopMost = true;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;
        MinimumSize = new Size(320, 220);
        Size = new Size(460, 340);

        var originalBox = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            Text = originalText,
        };
        var translatedBox = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            Text = translatedText,
        };

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        buttons.Controls.Add(MakeButton("复制原文", () => Clipboard.SetText(originalText)));
        buttons.Controls.Add(MakeButton("复制译文", () => Clipboard.SetText(translatedText)));
        buttons.Controls.Add(MakeButton("关闭", Close));

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
            ColumnCount = 1,
            RowCount = 5,
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45f));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55f));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        layout.Controls.Add(new Label { Text = "原文", AutoSize = true }, 0, 0);
        layout.Controls.Add(originalBox, 0, 1);
        layout.Controls.Add(new Label { Text = "译文", AutoSize = true }, 0, 2);
        layout.Controls.Add(translatedBox, 0, 3);
        layout.Controls.Add(buttons, 0, 4);

        Controls.Add(layout);
        PositionNearCursor();
    }

    private static Button MakeButton(string text, Action onClick)
    {
        var button = new Button { Text = text, AutoSize = true, Margin = new Padding(0, 0, 6, 0) };
        button.Click += (_, _) => onClick();
        return button;
    }

    private void PositionNearCursor()
    {
        var pos = Cursor.Position;
        var area = Screen.FromPoint(pos).WorkingArea;
        Location = new Point(
            Math.Min(pos.X + 16, area.Right - Width),
            Math.Min(pos.Y + 16, area.Bottom - Height));
    }

    protected override bool ShowWithoutActivation => true;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
            Close();
        base.OnKeyDown(e);
    }
}
