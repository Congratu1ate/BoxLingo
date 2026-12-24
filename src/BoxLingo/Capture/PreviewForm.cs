namespace BoxLingo.Capture;

/// <summary>
/// 第 1 周临时预览窗口，用于验证截图链路；第 3 周将被"原文+译文"悬浮窗取代。
/// </summary>
public sealed class PreviewForm : Form
{
    public PreviewForm(Bitmap image)
    {
        Text = $"框译 · 截屏预览 {image.Width}×{image.Height}";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        TopMost = true;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(120, 80);

        var picture = new PictureBox
        {
            Image = image,
            SizeMode = PictureBoxSizeMode.Zoom,
            Dock = DockStyle.Fill,
        };
        Controls.Add(picture);

        ClientSize = FitSize(image);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
            Close();
        base.OnKeyDown(e);
    }

    private static Size FitSize(Image image)
    {
        const int max = 900;
        double scale = Math.Min(1.0, Math.Min(max / (double)image.Width, max / (double)image.Height));
        return new Size(Math.Max(120, (int)(image.Width * scale)), Math.Max(80, (int)(image.Height * scale)));
    }
}
