using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace BoxLingo.Capture;

/// <summary>
/// QQ 风格的框选遮罩：截屏底图 + 选区压暗 + 8 个调整手柄 + 尺寸信息条 + 底部操作栏。
/// 选区确定后自动写入剪贴板；点「翻译」后在选区旁弹出译文面板，遮罩保持打开。
/// </summary>
public sealed class SelectionOverlay : Form
{
    private enum DragMode { None, Creating, Moving, Resizing }

    private enum ToolAction { Translate, Save, Copy, Cancel, Confirm }

    private static readonly Color MaskColor = Color.FromArgb(120, 0, 0, 0);
    private static readonly Color BorderColor = Color.FromArgb(255, 0, 120, 215);
    private static readonly Color PanelColor = Color.FromArgb(225, 32, 34, 40);
    private static readonly Color HoverColor = Color.FromArgb(255, 0, 120, 215);
    private static readonly Color AccentColor = Color.FromArgb(255, 0, 120, 215);
    private static readonly Color TextColor = Color.FromArgb(255, 245, 247, 250);
    private static readonly Color HintColor = Color.FromArgb(255, 230, 234, 240);
    private static readonly Color TranslationPanelColor = Color.FromArgb(255, 20, 26, 38);
    private static readonly Color TranslationTextColor = Color.FromArgb(255, 245, 248, 252);

    private static readonly Font UiFont = new("Microsoft YaHei UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
    private static readonly Font HintFont = new("Microsoft YaHei UI", 10f, FontStyle.Regular, GraphicsUnit.Point);
    private static readonly Font TranslationFont = new("Microsoft YaHei UI", 11.5f, FontStyle.Regular, GraphicsUnit.Point);

    private static readonly ToolAction[] Tools =
    {
        ToolAction.Translate, ToolAction.Save, ToolAction.Copy, ToolAction.Cancel, ToolAction.Confirm,
    };

    private static readonly string[] ToolLabels = { "翻译", "保存", "复制", "取消", "完成" };

    private readonly Bitmap _screenshot;
    private readonly Func<Bitmap, Task<string>>? _translateAsync;

    private Rectangle _selection = Rectangle.Empty;
    private DragMode _mode = DragMode.None;
    private Point _dragStart;
    private Rectangle _dragStartRect;
    private int _handleIndex = -1;

    private int _hoverButton = -1;
    private int _pressedButton = -1;
    private string _status = "";

    private bool _isTranslating;
    private string _translationText = "";
    private int _translateVersion;
    private readonly TextBox _translationBox;

    /// <summary>选中的区域（屏幕物理坐标）。</summary>
    public Rectangle SelectedRegion { get; private set; }

    public bool HasSelection => _selection.Width > 0 && _selection.Height > 0;

    public SelectionOverlay(Bitmap screenshot, Func<Bitmap, Task<string>>? translateAsync = null)
    {
        _screenshot = screenshot;
        _translateAsync = translateAsync;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = SystemInformation.VirtualScreen;
        TopMost = true;
        ShowInTaskbar = false;
        BackColor = Color.Black;
        Cursor = Cursors.Cross;
        DoubleBuffered = true;
        KeyPreview = true;

        _translationBox = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            WordWrap = true,
            BackColor = TranslationPanelColor,
            ForeColor = TranslationTextColor,
            Font = TranslationFont,
            Visible = false,
            TabStop = true,
            ShortcutsEnabled = true,
            Cursor = Cursors.IBeam,
        };
        Controls.Add(_translationBox);
    }

    // ---------- 尺寸换算 ----------

    private float Sc(float v) => v * DeviceDpi / 96f;

    private int Si(float v) => (int)Math.Round(Sc(v));

    // ---------- 几何 ----------

    private Rectangle GetToolbarRect()
    {
        if (!HasSelection) return Rectangle.Empty;

        var bw = Si(62);
        var bh = Si(30);
        var gap = Si(4);
        var pad = Si(10);
        var width = pad * 2 + Tools.Length * bw + (Tools.Length - 1) * gap;
        var height = pad * 2 + bh;

        var x = _selection.Left + (_selection.Width - width) / 2;
        x = Math.Clamp(x, Si(4), Math.Max(Si(4), ClientSize.Width - width - Si(4)));

        var y = _selection.Bottom + Si(8);
        if (y + height > ClientSize.Height - Si(4))
            y = _selection.Bottom - height - Si(8); // 下方空间不足：放进选区内侧底部
        y = Math.Clamp(y, Si(4), Math.Max(Si(4), ClientSize.Height - height - Si(4)));

        return new Rectangle(x, y, width, height);
    }

    private Rectangle GetButtonRect(Rectangle toolbar, int index)
    {
        var bw = Si(62);
        var bh = Si(30);
        var gap = Si(4);
        var pad = Si(10);
        return new Rectangle(toolbar.Left + pad + index * (bw + gap), toolbar.Top + pad, bw, bh);
    }

    private static Point[] GetHandleCenters(Rectangle r)
    {
        return new[]
        {
            new Point(r.Left, r.Top),
            new Point(r.Left + r.Width / 2, r.Top),
            new Point(r.Right, r.Top),
            new Point(r.Right, r.Top + r.Height / 2),
            new Point(r.Right, r.Bottom),
            new Point(r.Left + r.Width / 2, r.Bottom),
            new Point(r.Left, r.Bottom),
            new Point(r.Left, r.Top + r.Height / 2),
        };
    }

    private int HitHandle(Point p)
    {
        if (!HasSelection) return -1;
        var centers = GetHandleCenters(_selection);
        var radius = Si(9);
        for (var i = 0; i < centers.Length; i++)
        {
            if (Math.Abs(p.X - centers[i].X) <= radius && Math.Abs(p.Y - centers[i].Y) <= radius)
                return i;
        }
        return -1;
    }

    private int HitButton(Point p)
    {
        if (!HasSelection) return -1;
        var toolbar = GetToolbarRect();
        if (!toolbar.Contains(p)) return -1;
        for (var i = 0; i < Tools.Length; i++)
            if (GetButtonRect(toolbar, i).Contains(p))
                return i;
        return -1;
    }

    private bool InTranslationPanel(Point p)
    {
        if (string.IsNullOrEmpty(_translationText) || !HasSelection) return false;
        return GetTranslationPanelRect().Contains(p);
    }

    private void UpdateCursor(Point p)
    {
        if (HitButton(p) >= 0)
        {
            Cursor = Cursors.Hand;
            return;
        }

        if (InTranslationPanel(p))
        {
            Cursor = Cursors.Default;
            return;
        }

        var handle = HitHandle(p);
        if (handle >= 0)
        {
            Cursor = handle switch
            {
                0 or 4 => Cursors.SizeNWSE,
                2 or 6 => Cursors.SizeNESW,
                1 or 5 => Cursors.SizeNS,
                3 or 7 => Cursors.SizeWE,
                _ => Cursors.Default,
            };
            return;
        }

        Cursor = HasSelection && _selection.Contains(p) ? Cursors.SizeAll : Cursors.Cross;
    }

    // ---------- 交互 ----------

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            var button = HitButton(e.Location);
            if (button >= 0)
            {
                _pressedButton = button;
                Invalidate();
                base.OnMouseDown(e);
                return;
            }

            if (InTranslationPanel(e.Location))
            {
                base.OnMouseDown(e);
                return;
            }

            var handle = HitHandle(e.Location);
            if (handle >= 0)
            {
                _mode = DragMode.Resizing;
                _handleIndex = handle;
                _dragStart = e.Location;
                _dragStartRect = _selection;
            }
            else if (HasSelection && _selection.Contains(e.Location))
            {
                _mode = DragMode.Moving;
                _dragStart = e.Location;
                _dragStartRect = _selection;
            }
            else
            {
                _mode = DragMode.Creating;
                _dragStart = e.Location;
                _selection = new Rectangle(e.Location, Size.Empty);
                ClearTranslation();
                _status = "";
                _hoverButton = -1;
            }

            UpdateCursor(e.Location);
            Invalidate();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_mode == DragMode.None)
        {
            var hover = HitButton(e.Location);
            if (hover != _hoverButton)
            {
                _hoverButton = hover;
                Invalidate();
            }
            UpdateCursor(e.Location);
        }
        else if (_mode == DragMode.Creating)
        {
            SetSelection(NormalizeRect(_dragStart, e.Location));
        }
        else if (_mode == DragMode.Moving)
        {
            var dx = e.X - _dragStart.X;
            var dy = e.Y - _dragStart.Y;
            var x = Math.Clamp(_dragStartRect.X + dx, 0, Math.Max(0, ClientSize.Width - _dragStartRect.Width));
            var y = Math.Clamp(_dragStartRect.Y + dy, 0, Math.Max(0, ClientSize.Height - _dragStartRect.Height));
            SetSelection(new Rectangle(x, y, _dragStartRect.Width, _dragStartRect.Height));
        }
        else if (_mode == DragMode.Resizing)
        {
            SetSelection(ResizeFromHandle(_dragStartRect, _handleIndex, e.X - _dragStart.X, e.Y - _dragStart.Y));
        }

        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            if (_pressedButton >= 0)
            {
                var idx = _pressedButton;
                _pressedButton = -1;
                if (HasSelection && GetButtonRect(GetToolbarRect(), idx).Contains(e.Location))
                    ExecuteTool(idx);
                Invalidate();
                base.OnMouseUp(e);
                return;
            }

            if (_mode != DragMode.None)
            {
                _mode = DragMode.None;
                if (_selection.Width < 2 || _selection.Height < 2)
                {
                    _selection = Rectangle.Empty;
                    ClearTranslation();
                    _status = "";
                }
                else
                {
                    CopySelectionToClipboard(); // 选区确定后立即进剪贴板
                }
                Invalidate();
            }
        }
        base.OnMouseUp(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        var editing = ActiveControl == _translationBox;

        if (!editing && e.KeyCode == Keys.Enter && HasSelection)
        {
            if (e.Control)
                _ = RequestTranslationAsync();
            else
                Finish();
            return;
        }

        if (!editing && e.Control && e.KeyCode == Keys.C && HasSelection)
        {
            CopySelectionToClipboard();
            Invalidate();
            return;
        }

        base.OnKeyDown(e);
    }

    private void SetSelection(Rectangle rect)
    {
        if (rect == _selection) return;
        _selection = rect;
        ClearTranslation();
        Invalidate();
    }

    private Rectangle ResizeFromHandle(Rectangle start, int handle, int dx, int dy)
    {
        int left = start.Left, top = start.Top, right = start.Right, bottom = start.Bottom;

        if (handle is 0 or 6 or 7) left += dx;
        if (handle is 2 or 3 or 4) right += dx;
        if (handle is 0 or 1 or 2) top += dy;
        if (handle is 4 or 5 or 6) bottom += dy;

        left = Math.Clamp(left, 0, ClientSize.Width);
        right = Math.Clamp(right, 0, ClientSize.Width);
        top = Math.Clamp(top, 0, ClientSize.Height);
        bottom = Math.Clamp(bottom, 0, ClientSize.Height);

        var x = Math.Min(left, right);
        var y = Math.Min(top, bottom);
        var w = Math.Max(left, right) - x;
        var h = Math.Max(top, bottom) - y;

        if (w < 4) w = 4;
        if (h < 4) h = 4;

        return new Rectangle(x, y, w, h);
    }

    private static Rectangle NormalizeRect(Point a, Point b) => Rectangle.FromLTRB(
        Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));

    // ---------- 工具栏动作 ----------

    private void ExecuteTool(int index)
    {
        switch (Tools[index])
        {
            case ToolAction.Translate:
                _ = RequestTranslationAsync();
                break;
            case ToolAction.Confirm:
                Finish();
                break;
            case ToolAction.Cancel:
                DialogResult = DialogResult.Cancel;
                Close();
                break;
            case ToolAction.Copy:
                CopySelectionToClipboard();
                break;
            case ToolAction.Save:
                SaveSelection();
                break;
        }
    }

    private void Finish()
    {
        if (!HasSelection) return;
        SelectedRegion = ToScreen(_selection);
        DialogResult = DialogResult.OK;
        Close();
    }

    // ---------- 翻译（遮罩保持打开，结果面板显示在选区旁） ----------

    private async Task RequestTranslationAsync()
    {
        if (!HasSelection || _isTranslating)
            return;

        if (_translateAsync is null)
        {
            _translationText = "翻译不可用。";
            Invalidate();
            return;
        }

        _isTranslating = true;
        var version = ++_translateVersion;
        _translationText = "翻译中…";
        UpdateTranslationBox();
        Invalidate();

        try
        {
            using var cropped = CropSelection();
            var result = await _translateAsync(cropped);
            if (version == _translateVersion)
                _translationText = result;
        }
        catch (Exception ex)
        {
            if (version == _translateVersion)
                _translationText = "翻译失败：" + ex.Message;
        }
        finally
        {
            if (version == _translateVersion)
                _isTranslating = false;
            UpdateTranslationBox();
            Invalidate();
        }
    }

    private void ClearTranslation()
    {
        _translateVersion++;
        _isTranslating = false;
        _translationText = "";
        _translationBox.Visible = false;
    }

    private void UpdateTranslationBox()
    {
        if (string.IsNullOrEmpty(_translationText) || !HasSelection)
        {
            _translationBox.Visible = false;
            return;
        }

        var rect = GetTranslationPanelRect();
        if (rect.IsEmpty)
        {
            _translationBox.Visible = false;
            return;
        }

        var pad = Si(14);
        _translationBox.Bounds = new Rectangle(
            rect.Left + pad,
            rect.Top + pad,
            Math.Max(1, rect.Width - pad * 2),
            Math.Max(1, rect.Height - pad * 2));
        _translationBox.Text = _translationText;
        if (!_translationBox.Visible)
            _translationBox.Visible = true;
    }

    /// <summary>
    /// 译文面板位置：优先选区右侧，其次左侧；左右都放不下时上下二选一（空间更大的一侧）；
    /// 四周都没空间（如全屏选区）时退回到选区内部左上角。
    /// </summary>
    private Rectangle GetTranslationPanelRect()
    {
        if (string.IsNullOrEmpty(_translationText) || !HasSelection)
            return Rectangle.Empty;

        var origin = SystemInformation.VirtualScreen.Location;
        var sel = ToScreen(_selection);
        var area = Screen.FromRectangle(sel).WorkingArea;
        var areaClient = new Rectangle(area.Left - origin.X, area.Top - origin.Y, area.Width, area.Height);

        var gap = Si(10);
        var pad = Si(14);
        var width = Math.Min(Si(320), Math.Max(Si(160), areaClient.Width - gap * 2));

        const TextFormatFlags flags = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding;
        var measured = TextRenderer.MeasureText(_translationText, TranslationFont,
            new Size(Math.Max(1, width - pad * 2), 0), flags);
        var height = Math.Max(Si(60), measured.Height + pad * 2 + Si(6));

        var rightSpace = areaClient.Right - (_selection.Right + gap);
        var leftSpace = (_selection.Left - gap) - areaClient.Left;
        var topSpace = (_selection.Top - gap) - areaClient.Top;
        var bottomSpace = areaClient.Bottom - (_selection.Bottom + gap);

        int x, y;

        if (rightSpace >= width)
        {
            x = _selection.Right + gap;
            y = _selection.Top;
        }
        else if (leftSpace >= width)
        {
            x = _selection.Left - gap - width;
            y = _selection.Top;
        }
        else if (topSpace >= Si(40) || bottomSpace >= Si(40))
        {
            // 左右都狭窄 → 上下二选一（空间更大的一侧）
            if (bottomSpace >= topSpace)
            {
                x = _selection.Left;
                y = _selection.Bottom + gap;
                height = Math.Min(height, Math.Max(Si(40), bottomSpace));
            }
            else
            {
                x = _selection.Left;
                height = Math.Min(height, Math.Max(Si(40), topSpace));
                y = _selection.Top - gap - height;
            }
        }
        else
        {
            // 四周都没有空间：退回选区内部左上角
            x = _selection.Left + gap;
            y = _selection.Top + gap;
            width = Math.Min(width, Math.Max(Si(120), _selection.Width - gap * 2));
            height = Math.Min(height, Math.Max(Si(60), _selection.Height - gap * 2));
        }

        x = Math.Clamp(x, areaClient.Left, Math.Max(areaClient.Left, areaClient.Right - width));
        y = Math.Clamp(y, areaClient.Top, Math.Max(areaClient.Top, areaClient.Bottom - height));

        return new Rectangle(x, y, width, height);
    }

    private void DrawTranslationPanel(Graphics g)
    {
        if (string.IsNullOrEmpty(_translationText) || !HasSelection)
            return;

        var rect = GetTranslationPanelRect();
        if (rect.IsEmpty) return;

        using var path = RoundRect(rect, Si(10));
        using var bg = new SolidBrush(TranslationPanelColor);
        g.FillPath(bg, path);
        using var border = new Pen(Color.FromArgb(140, 110, 160, 255), Sc(1f));
        g.DrawPath(border, path);

        // 译文文字由子控件 _translationBox 绘制（只读 TextBox，可选中复制）
    }

    // ---------- 剪贴板 / 保存 ----------

    private void CopySelectionToClipboard()
    {
        if (!HasSelection) return;

        try
        {
            using var cropped = CropSelection();
            for (var attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    Clipboard.SetImage(cropped);
                    _status = "已复制到剪贴板";
                    return;
                }
                catch (ExternalException)
                {
                    Thread.Sleep(60);
                }
            }
            _status = "写入剪贴板失败";
        }
        catch (Exception ex)
        {
            _status = "复制失败：" + ex.Message;
        }
    }

    private void SaveSelection()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "保存截图",
            Filter = "PNG 图片 (*.png)|*.png",
            FileName = $"框译_{DateTime.Now:yyyyMMdd_HHmmss}.png",
            OverwritePrompt = true,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            using var bitmap = CropSelection();
            bitmap.Save(dialog.FileName, ImageFormat.Png);
            _status = "已保存：" + Path.GetFileName(dialog.FileName);
        }
        catch (Exception ex)
        {
            _status = "保存失败：" + ex.Message;
        }
    }

    private Bitmap CropSelection()
    {
        var rect = ToScreen(_selection);
        return CaptureService.Crop(_screenshot, rect, SystemInformation.VirtualScreen.Location);
    }

    private Rectangle ToScreen(Rectangle clientRect)
    {
        var origin = SystemInformation.VirtualScreen.Location;
        return new Rectangle(origin.X + clientRect.X, origin.Y + clientRect.Y, clientRect.Width, clientRect.Height);
    }

    // ---------- 绘制 ----------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        g.DrawImageUnscaled(_screenshot, 0, 0);

        if (!HasSelection)
        {
            using var mask = new SolidBrush(MaskColor);
            g.FillRectangle(mask, ClientRectangle);
            DrawHint(g);
            base.OnPaint(e);
            return;
        }

        var r = _selection;
        using (var mask = new SolidBrush(MaskColor))
        {
            g.FillRectangle(mask, 0, 0, ClientSize.Width, r.Top);
            g.FillRectangle(mask, 0, r.Bottom, ClientSize.Width, ClientSize.Height - r.Bottom);
            g.FillRectangle(mask, 0, r.Top, r.Left, r.Height);
            g.FillRectangle(mask, r.Right, r.Top, ClientSize.Width - r.Right, r.Height);
        }

        using (var pen = new Pen(BorderColor, Sc(1.5f)))
            g.DrawRectangle(pen, r);

        DrawTranslationPanel(g);
        DrawHandles(g, r);
        DrawInfoBar(g);
        DrawToolbar(g);

        base.OnPaint(e);
    }

    private void DrawHint(Graphics g)
    {
        const string hint = "拖动鼠标框选区域 · Esc 取消 · Enter 完成 · 点「翻译」在旁侧显示译文";
        var size = TextRenderer.MeasureText(hint, HintFont);
        var w = size.Width + Si(28);
        var h = size.Height + Si(14);
        var rect = new Rectangle((ClientSize.Width - w) / 2, Si(24), w, h);

        using var path = RoundRect(rect, Si(8));
        using var brush = new SolidBrush(PanelColor);
        g.FillPath(brush, path);
        TextRenderer.DrawText(g, hint, HintFont, rect, HintColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private void DrawHandles(Graphics g, Rectangle r)
    {
        var radius = Sc(4.5f);
        using var fill = new SolidBrush(Color.White);
        using var pen = new Pen(BorderColor, Sc(1.5f));
        foreach (var c in GetHandleCenters(r))
        {
            g.FillEllipse(fill, c.X - radius, c.Y - radius, radius * 2, radius * 2);
            g.DrawEllipse(pen, c.X - radius, c.Y - radius, radius * 2, radius * 2);
        }
    }

    private void DrawInfoBar(Graphics g)
    {
        var text = $"{_selection.Width} × {_selection.Height}";
        if (!string.IsNullOrEmpty(_status))
            text += "  ·  " + _status;

        var textSize = TextRenderer.MeasureText(text, UiFont);
        var pad = Si(10);
        var h = Si(26);
        var w = textSize.Width + pad * 2;

        var x = Math.Clamp(_selection.Left, Si(4), Math.Max(Si(4), ClientSize.Width - w - Si(4)));
        var y = _selection.Top - h - Si(6);
        if (y < Si(4))
            y = _selection.Top + Si(6);

        var rect = new Rectangle(x, y, w, h);
        using var path = RoundRect(rect, Si(6));
        using var brush = new SolidBrush(PanelColor);
        g.FillPath(brush, path);
        TextRenderer.DrawText(g, text, UiFont, rect, TextColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private void DrawToolbar(Graphics g)
    {
        var toolbar = GetToolbarRect();
        using (var path = RoundRect(toolbar, Si(8)))
        using (var brush = new SolidBrush(PanelColor))
            g.FillPath(brush, path);

        for (var i = 0; i < Tools.Length; i++)
        {
            var rect = GetButtonRect(toolbar, i);
            var primary = Tools[i] == ToolAction.Confirm;
            if (primary || i == _hoverButton || i == _pressedButton)
            {
                using var p = RoundRect(rect, Si(6));
                using var b = new SolidBrush(primary ? AccentColor : HoverColor);
                g.FillPath(b, p);
            }

            TextRenderer.DrawText(g, ToolLabels[i], UiFont, rect, TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    private static GraphicsPath RoundRect(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0 || rect.Width <= 0 || rect.Height <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }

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
