using System.Drawing.Drawing2D;
using GFNKeepAlive.Interop;

namespace GFNKeepAlive.UI;

internal static class TrayIcons
{
    public static Icon Create(Color accent, bool boldRing)
    {
        const int size = 32;
        using var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        using (var bg = new SolidBrush(Color.FromArgb(20, 24, 30)))
            g.FillEllipse(bg, 2, 2, size - 4, size - 4);

        using (var ring = new Pen(accent, boldRing ? 2.8f : 2.0f))
            g.DrawEllipse(ring, 3, 3, size - 6, size - 6);

        using (var body = new Pen(Color.FromArgb(236, 241, 247), 1.8f))
        using (var path = Theme.RoundedRect(new RectangleF(10.5f, 8.0f, 11.0f, 16.0f), 5.2f))
            g.DrawPath(body, path);

        using (var wheel = new SolidBrush(accent))
            g.FillEllipse(wheel, 14.3f, 11.2f, 3.4f, 4.8f);

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using Icon tmp = Icon.FromHandle(hIcon);
            return (Icon)tmp.Clone();
        }
        finally
        {
            Win32.DestroyIcon(hIcon);
        }
    }
}
