using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace GFNKeepAlive.UI.Controls;

internal sealed class ActionButton : Control
{
    private readonly System.Windows.Forms.Timer _animTimer;
    private long _lastTick;
    private bool _hovered;
    private bool _pressed;
    private float _hoverAmt;
    private float _pressAmt;

    private Color _currentBg = Theme.Accent;
    private Color _normalBg = Theme.Accent;
    private Color _hoverBg = Theme.AccentHover;
    private Color _pressedBg = Theme.AccentPressed;
    private Color _borderColor = Color.Transparent;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 9;

    public ActionButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);

        BackColor = Theme.Bg;
        ForeColor = Theme.DarkOnAccent;
        Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
        Cursor = Cursors.Hand;

        _animTimer = new System.Windows.Forms.Timer { Interval = 16 };
        _animTimer.Tick += OnAnimate;
    }

    public void SetPalette(Color normal, Color hover, Color pressed, Color text, Color border)
    {
        _normalBg = normal;
        _hoverBg = hover;
        _pressedBg = pressed;
        ForeColor = text;
        _borderColor = border;

        if (!IsHandleCreated)
        {
            _currentBg = normal;
            Invalidate();
            return;
        }

        StartAnim();
    }

    private void StartAnim()
    {
        if (!_animTimer.Enabled)
        {
            _lastTick = Stopwatch.GetTimestamp();
            _animTimer.Start();
        }
    }

    private void OnAnimate(object? sender, EventArgs e)
    {
        long now = Stopwatch.GetTimestamp();
        float dt = Math.Clamp((now - _lastTick) / (float)Stopwatch.Frequency, 0.001f, 0.05f);
        _lastTick = now;

        float targetHover = _hovered ? 1f : 0f;
        float targetPress = _pressed ? 1f : 0f;

        _hoverAmt = Theme.Damp(_hoverAmt, targetHover, 18f, dt);
        _pressAmt = Theme.Damp(_pressAmt, targetPress, 24f, dt);

        Color goalBg = Theme.Lerp(Theme.Lerp(_normalBg, _hoverBg, _hoverAmt), _pressedBg, _pressAmt);
        _currentBg = Theme.Lerp(_currentBg, goalBg, 1f - MathF.Exp(-16f * dt));

        int colorDiff = Math.Abs(_currentBg.R - goalBg.R)
                      + Math.Abs(_currentBg.G - goalBg.G)
                      + Math.Abs(_currentBg.B - goalBg.B);

        if (colorDiff <= 2 && _hoverAmt == targetHover && _pressAmt == targetPress)
        {
            _currentBg = goalBg;
            _animTimer.Stop();
        }

        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        StartAnim();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        _pressed = false;
        StartAnim();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            _pressed = true;
            StartAnim();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_pressed)
        {
            _pressed = false;
            StartAnim();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        float inset = _pressAmt * 0.8f;
        var rect = new RectangleF(0.5f + inset, 0.5f + inset, Width - 1f - inset * 2f, Height - 1f - inset * 2f);

        using var path = Theme.RoundedRect(rect, CornerRadius);
        using var fill = new SolidBrush(_currentBg);
        g.FillPath(fill, path);

        if (_borderColor.A > 0)
        {
            using var pen = new Pen(_borderColor, 1f);
            g.DrawPath(pen, path);
        }

        TextRenderer.DrawText(
            g,
            Text,
            Font,
            ClientRectangle,
            ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _animTimer.Dispose();
        base.Dispose(disposing);
    }
}
