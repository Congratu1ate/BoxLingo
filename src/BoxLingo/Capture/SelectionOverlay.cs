namespace BoxLingo.Capture;

/// <summary>
/// 全屏框选遮罩：以冻结的截屏为底图，选区外半透明压暗，Esc 取消，松开左键完成。
/// </summary>
public sealed class SelectionOverlay : Form
{
    private static readonly Color MaskColor = Color.FromArgb(120, 0, 0, 0);
    private static readonly Color BorderColor = Color.FromArgb(255, 0, 120, 215);
    private static readonly Font SizeFont = new("Segoe UI", 9f);

    private readonly Bitmap _screenshot;

    private Point _start;
    private Rectangle _selection = Rectangle.Empty;
    private bool _dragging;

    /// <summary>选中的区域（屏幕物理坐标）。</summary>
    public Rectangle SelectedRegion { get; private set; }

    public bool HasSelection { get; private set; }

    public SelectionOverlay(Bitmap screenshot)
    {
        _screenshot = screenshot;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = SystemInformation.VirtualScreen;
        TopMost = true;
        ShowInTaskbar = false;
        BackColor = Color.Black;
        Cursor = Cursors.Cross;
        DoubleBuffered = true;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _dragging = true;
            _start = e.Location;
            _selection = new Rectangle(e.Location, Size.Empty);
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging)
        {
            _selection = Normalize(_start, e.Location);
            Invalidate();
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_dragging && e.Button == MouseButtons.Left)
        {
            _dragging = false;
            _selection = Normalize(_start, e.Location);
            if (_selection.Width >= 2 && _selection.Height >= 2)
            {
                SelectedRegion = ToScreen(_selection);
                HasSelection = true;
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            _selection = Rectangle.Empty;
            Invalidate();
        }
        base.OnMouseUp(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            HasSelection = false;
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        // 以热键按下时抓到的截屏为底图（与屏幕 1:1 对齐），避免色键透明在部分机器上整屏变紫
        e.Graphics.DrawImageUnscaled(_screenshot, 0, 0);

        if (_selection.Width > 0 && _selection.Height > 0)
        {
            var r = _selection;

            using var mask = new SolidBrush(MaskColor);
            e.Graphics.FillRectangle(mask, 0, 0, ClientSize.Width, r.Top);
            e.Graphics.FillRectangle(mask, 0, r.Bottom, ClientSize.Width, ClientSize.Height - r.Bottom);
            e.Graphics.FillRectangle(mask, 0, r.Top, r.Left, r.Height);
            e.Graphics.FillRectangle(mask, r.Right, r.Top, ClientSize.Width - r.Right, r.Height);

            using var pen = new Pen(BorderColor, 1.5f);
            e.Graphics.DrawRectangle(pen, r);

            var label = $"{r.Width} × {r.Height}";
            var textX = Math.Min(r.Left + 4, Math.Max(0, ClientSize.Width - 90));
            var textY = r.Top >= 22 ? r.Top - 20 : r.Top + 4;
            using var textBrush = new SolidBrush(Color.White);
            e.Graphics.DrawString(label, SizeFont, textBrush, textX, textY);
        }
        else
        {
            using var mask = new SolidBrush(MaskColor);
            e.Graphics.FillRectangle(mask, ClientRectangle);
        }

        base.OnPaint(e);
    }

    private Rectangle ToScreen(Rectangle clientRect)
    {
        var origin = SystemInformation.VirtualScreen.Location;
        return new Rectangle(origin.X + clientRect.X, origin.Y + clientRect.Y, clientRect.Width, clientRect.Height);
    }

    private static Rectangle Normalize(Point a, Point b) => Rectangle.FromLTRB(
        Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
}
