using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace BoxLingo.App;

/// <summary>品牌风格的托盘右键菜单：白底圆角 + 浅蓝圆角悬停 + 图标 + 右对齐快捷键。</summary>
internal sealed class BrandContextMenu : ContextMenuStrip
{
    internal static readonly Color TextPrimary = Color.FromArgb(22, 31, 51);
    internal static readonly Color TextDisabled = Color.FromArgb(160, 170, 188);
    internal static readonly Color HoverBack = Color.FromArgb(232, 240, 255);
    internal static readonly Color BorderColor = Color.FromArgb(214, 224, 240);
    internal static readonly Color SeparatorColor = Color.FromArgb(228, 233, 241);

    public BrandContextMenu()
    {
        Renderer = new BrandMenuRenderer();
        BackColor = Color.White;
        ForeColor = TextPrimary;
        Font = new Font("Microsoft YaHei UI", 9.5f);
        DropShadowEnabled = true;
        ShowImageMargin = true;
        ShowCheckMargin = false;
        Padding = new Padding(6);
        ImageScalingSize = new Size(20, 20);
    }

    public ToolStripMenuItem AddAction(string text, string? shortcut, Image? icon, Action onClick)
    {
        var item = new ToolStripMenuItem(text)
        {
            Image = icon,
            ImageScaling = ToolStripItemImageScaling.None,
            Padding = new Padding(6, 5, 8, 5),
            Font = Font,
        };
        if (!string.IsNullOrEmpty(shortcut))
        {
            item.ShortcutKeyDisplayString = shortcut;
            item.ShowShortcutKeys = true;
        }
        item.Click += (_, _) => onClick();
        Items.Add(item);
        return item;
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        ApplyRoundRegion();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Visible) ApplyRoundRegion();
    }

    private void ApplyRoundRegion()
    {
        if (Width <= 0 || Height <= 0) return;
        using var path = RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 10);
        Region = new Region(path);
    }

    internal static GraphicsPath RoundRect(Rectangle rect, int radius)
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

    private sealed class BrandMenuRenderer : ToolStripProfessionalRenderer
    {
        public BrandMenuRenderer() : base(new BrandColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(Color.White);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            // 不绘制默认的灰色图片栏
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(2, 1, e.Item.Width - 4, e.Item.Height - 2);
            using var path = RoundRect(rect, 6);
            using var brush = new SolidBrush(HoverBack);
            g.FillPath(brush, path);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? TextPrimary : TextDisabled;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            var g = e.Graphics;
            var y = e.Item.Height / 2;
            using var pen = new Pen(SeparatorColor, 1f);
            g.DrawLine(pen, 12, y, e.Item.Width - 12, y);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = RoundRect(new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1), 10);
            using var pen = new Pen(BorderColor, 1f);
            g.DrawPath(pen, path);
        }
    }

    private sealed class BrandColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Color.White;
        public override Color ImageMarginGradientBegin => Color.White;
        public override Color ImageMarginGradientMiddle => Color.White;
        public override Color ImageMarginGradientEnd => Color.White;
        public override Color MenuBorder => BorderColor;
        public override Color MenuItemSelected => HoverBack;
        public override Color MenuItemSelectedGradientBegin => HoverBack;
        public override Color MenuItemSelectedGradientEnd => HoverBack;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color SeparatorDark => SeparatorColor;
        public override Color SeparatorLight => SeparatorColor;
    }
}

/// <summary>托盘菜单的小图标（32px 矢量手绘）。</summary>
internal static class TrayIcons
{
    private static readonly Color BrandBlue = Color.FromArgb(36, 107, 222);
    private static readonly Color InkGray = Color.FromArgb(95, 112, 145);
    private static readonly Color Danger = Color.FromArgb(202, 92, 92);

    public static readonly Image Screenshot = Create(g =>
    {
        using var pen = new Pen(BrandBlue, 2.8f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        // 四角取景框
        g.DrawLines(pen, new[] { new PointF(12, 6), new PointF(6, 6), new PointF(6, 12) });
        g.DrawLines(pen, new[] { new PointF(20, 6), new PointF(26, 6), new PointF(26, 12) });
        g.DrawLines(pen, new[] { new PointF(26, 20), new PointF(26, 26), new PointF(20, 26) });
        g.DrawLines(pen, new[] { new PointF(12, 26), new PointF(6, 26), new PointF(6, 20) });
        // 两条文字线
        g.DrawLine(pen, 12, 13, 20, 13);
        g.DrawLine(pen, 12, 19, 18, 19);
    });

    public static readonly Image Settings = Create(g =>
    {
        using var pen = new Pen(InkGray, 2.2f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
        };
        const float cx = 16, cy = 16;
        g.DrawEllipse(pen, cx - 6, cy - 6, 12, 12);
        for (var i = 0; i < 8; i++)
        {
            var a = i * Math.PI / 4;
            var p1 = new PointF(cx + (float)Math.Cos(a) * 7.2f, cy + (float)Math.Sin(a) * 7.2f);
            var p2 = new PointF(cx + (float)Math.Cos(a) * 10.2f, cy + (float)Math.Sin(a) * 10.2f);
            g.DrawLine(pen, p1, p2);
        }
    });

    public static readonly Image Exit = Create(g =>
    {
        using var pen = new Pen(Danger, 2.8f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
        };
        g.DrawArc(pen, 6, 6, 20, 20, -50, 260);
        g.DrawLine(pen, 16, 5, 16, 15);
    });

    private static Bitmap Create(Action<Graphics> draw)
    {
        var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        draw(g);
        return bmp;
    }
}
