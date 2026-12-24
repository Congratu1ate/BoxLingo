using System.Drawing.Imaging;

namespace BoxLingo.Capture;

public static class CaptureService
{
    public static Bitmap Capture(Rectangle screenRegion)
    {
        if (screenRegion.Width <= 0 || screenRegion.Height <= 0)
            throw new ArgumentException("截图区域尺寸无效。", nameof(screenRegion));

        var bitmap = new Bitmap(screenRegion.Width, screenRegion.Height, PixelFormat.Format32bppArgb);
        try
        {
            using var graphics = Graphics.FromImage(bitmap);
            graphics.CopyFromScreen(screenRegion.Location, Point.Empty, screenRegion.Size);
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    /// <summary>
    /// 从全屏位图里按屏幕坐标裁剪指定区域。
    /// </summary>
    public static Bitmap Crop(Bitmap source, Rectangle screenRegion, Point screenOrigin)
    {
        var rect = new Rectangle(
            screenRegion.X - screenOrigin.X,
            screenRegion.Y - screenOrigin.Y,
            screenRegion.Width,
            screenRegion.Height);
        return source.Clone(rect, source.PixelFormat);
    }
}
