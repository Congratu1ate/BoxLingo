using BoxLingo.App;

namespace BoxLingo.Capture;

/// <summary>钉在桌面上的截图窗口：置顶、可拖动、右键取消钉住、双击关闭。</summary>
public sealed class PinnedImageForm : Form
{
    private readonly Bitmap _image;
    private bool _dragging;
    private Point _dragOffset;

    public PinnedImageForm(Bitmap image, Rectangle screenBounds)
    {
        _image = image;

        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Black;
        DoubleBuffered = true;
        Cursor = Cursors.SizeAll;
        KeyPreview = true;

        Bounds = screenBounds;
        Size = image.Size;

        var menu = new BrandContextMenu();
        menu.AddAction("取消钉住", null, TrayIcons.Exit, Close);
        ContextMenuStrip = menu;
    }

    protected override bool ShowWithoutActivation => true;

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.DrawImageUnscaled(_image, 0, 0);
        using var pen = new Pen(Color.FromArgb(120, 110, 160, 255), 1.5f);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            _dragging = true;
            _dragOffset = e.Location;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging)
        {
            var p = Cursor.Position;
            Location = new Point(p.X - _dragOffset.X, p.Y - _dragOffset.Y);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left)
            _dragging = false;
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button == MouseButtons.Left)
            Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            Close();
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        _image.Dispose();
    }
}
