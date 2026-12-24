namespace BoxLingo.Capture;

/// <summary>
/// 全屏半透明遮罩，用于鼠标框选区域；Esc 取消，松开左键完成。
/// </summary>
public sealed class SelectionOverlay : Form
{
    private static readonly Color KeyColor = Color.Magenta;
    private static readonly Color MaskColor = Color.FromArgb(120, 0, 0, 0);
    private static readonly Color BorderColor = Color.FromArgb(255, 0, 120, 215);

    private Point _start;
    private Rectangle _selection = Rectangle.Empty;
    private bool _dragging;

    /// <summary>选中的区域（屏幕物理坐标）。</summary>
    public Rectangle SelectedRegion { get; private set; }

    public bool HasSelection { get; private set; }

    public SelectionOverlay()
    {
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = SystemInformation.VirtualScreen;
        TopMost = true;
        ShowInTaskbar = false;
        BackColor = KeyColor;
        TransparencyKey = KeyColor;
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
        using var mask = new SolidBrush(MaskColor);
        e.Graphics.FillRectangle(mask, ClientRectangle);

        if (_selection.Width > 0 && _selection.Height > 0)
        {
            // 用透明色"抠洞"，露出原始屏幕
            using var hole = new SolidBrush(KeyColor);
            e.Graphics.FillRectangle(hole, _selection);

            using var pen = new Pen(BorderColor, 1.5f);
            e.Graphics.DrawRectangle(pen, _selection);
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
