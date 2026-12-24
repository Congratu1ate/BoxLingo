using System.Drawing.Drawing2D;

namespace BoxLingo.Result;

/// <summary>
/// 翻译结果原地悬浮层：无标题栏、不抢焦点，直接盖在截屏区域上显示译文；点击关闭，右键可复制译文。
/// </summary>
public sealed class TranslationOverlayForm : Form
{
    private const string Hint = "点击关闭";
    private const int Pad = 14;

    private readonly string _text;
    private readonly Font _font;
    private readonly Font _hintFont;
    private readonly Rectangle _textRect;
    private readonly Rectangle _hintRect;

    private static readonly Color PanelColor = Color.FromArgb(255, 20, 26, 38);
    private static readonly Color TextColor = Color.FromArgb(255, 245, 248, 252);
    private static readonly Color MutedColor = Color.FromArgb(255, 165, 180, 200);
    private static readonly Color BorderColor = Color.FromArgb(130, 110, 160, 255);

    public TranslationOverlayForm(string translatedText, Rectangle screenRegion)
    {
        _text = translatedText;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        BackColor = PanelColor;
        Opacity = 0.92;
        Cursor = Cursors.Hand;

        var area = Screen.FromRectangle(screenRegion).WorkingArea;
        var fontSize = Math.Clamp(screenRegion.Height / 12f, 10f, 24f);
        _font = new Font("Microsoft YaHei UI", fontSize, FontStyle.Regular, GraphicsUnit.Point);
        _hintFont = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular, GraphicsUnit.Point);

        var margin = 12;
        var width = Math.Min(area.Width - margin * 2, Math.Max(screenRegion.Width, 280));
        width = Math.Max(width, 200);
        var textWidth = width - Pad * 2;

        var flags = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding;
        var measured = TextRenderer.MeasureText(_text, _font, new Size(textWidth, 0), flags);
        var hintHeight = TextRenderer.MeasureText(Hint, _hintFont).Height;

        var height = measured.Height + Pad * 2 + hintHeight + 6;
        height = Math.Min(height, area.Height - margin * 2);

        _textRect = new Rectangle(Pad, Pad, textWidth, Math.Max(1, height - Pad * 2 - hintHeight - 6));
        _hintRect = new Rectangle(Pad, height - Pad - hintHeight, textWidth, hintHeight);

        var x = screenRegion.Left + (screenRegion.Width - width) / 2;
        var y = screenRegion.Top + (screenRegion.Height - height) / 2;
        x = Math.Clamp(x, area.Left, Math.Max(area.Left, area.Right - width));
        y = Math.Clamp(y, area.Top, Math.Max(area.Top, area.Bottom - height));

        Bounds = new Rectangle(x, y, width, height);

        using var path = RoundedRect(new Rectangle(0, 0, width, height), 12);
        Region = new Region(path);

        var menu = new ContextMenuStrip();
        menu.Items.Add("复制译文", null, (_, _) => Clipboard.SetText(_text));
        ContextMenuStrip = menu;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int WS_EX_NOACTIVATE = 0x08000000;
            const int WS_EX_TOOLWINDOW = 0x00000080;
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
            Close();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        using (var pen = new Pen(BorderColor, 1f))
            e.Graphics.DrawRectangle(pen, 0.5f, 0.5f, ClientSize.Width - 1f, ClientSize.Height - 1f);

        TextRenderer.DrawText(e.Graphics, _text, _font, _textRect, TextColor,
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        TextRenderer.DrawText(e.Graphics, Hint, _hintFont, _hintRect, MutedColor,
            TextFormatFlags.Right | TextFormatFlags.Bottom | TextFormatFlags.NoPadding);
    }

    private static GraphicsPath RoundedRect(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        if (d > rect.Width) d = rect.Width;
        if (d > rect.Height) d = rect.Height;

        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
