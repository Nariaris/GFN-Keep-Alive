using System.Drawing.Drawing2D;

namespace GFNKeepAlive.UI;

internal static class Theme
{
    public static readonly Color Bg = Color.FromArgb(14, 17, 22);
    public static readonly Color Card = Color.FromArgb(22, 27, 34);
    public static readonly Color CardInset = Color.FromArgb(16, 20, 26);
    public static readonly Color Border = Color.FromArgb(40, 48, 61);
    public static readonly Color Divider = Color.FromArgb(34, 41, 52);

    public static readonly Color Accent = Color.FromArgb(118, 185, 0);
    public static readonly Color AccentHover = Color.FromArgb(136, 210, 10);
    public static readonly Color AccentPressed = Color.FromArgb(98, 156, 0);
    public static readonly Color AccentSoftFill = Color.FromArgb(36, 54, 16);
    public static readonly Color AccentSoftBorder = Color.FromArgb(88, 138, 18);
    public static readonly Color AccentSoftText = Color.FromArgb(188, 242, 88);

    public static readonly Color Amber = Color.FromArgb(229, 169, 60);
    public static readonly Color AmberSoftBorder = Color.FromArgb(112, 86, 36);
    public static readonly Color Blue = Color.FromArgb(88, 166, 255);
    public static readonly Color Danger = Color.FromArgb(184, 52, 52);
    public static readonly Color DangerHover = Color.FromArgb(206, 66, 66);
    public static readonly Color DangerPressed = Color.FromArgb(154, 42, 42);

    public static readonly Color SecondaryBg = Color.FromArgb(32, 39, 49);
    public static readonly Color SecondaryHover = Color.FromArgb(44, 53, 66);
    public static readonly Color SecondaryPressed = Color.FromArgb(26, 32, 40);
    public static readonly Color RowHover = Color.FromArgb(30, 37, 47);

    public static readonly Color Muted = Color.FromArgb(104, 114, 128);
    public static readonly Color Text = Color.FromArgb(237, 242, 247);
    public static readonly Color TextDim = Color.FromArgb(142, 153, 168);
    public static readonly Color DarkOnAccent = Color.FromArgb(12, 18, 8);
    public static readonly Color SwitchTrackOff = Color.FromArgb(48, 57, 70);

    public static Color Lerp(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }

    public static float Damp(float current, float target, float speed, float dt)
    {
        float factor = 1f - MathF.Exp(-speed * dt);
        float next = current + (target - current) * factor;
        return MathF.Abs(target - next) < 0.002f ? target : next;
    }

    public static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
        var path = new GraphicsPath();
        if (d <= 0.5f)
        {
            path.AddRectangle(rect);
            return path;
        }

        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
