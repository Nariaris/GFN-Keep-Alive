using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace GFNKeepAlive.UI.Controls;

internal sealed class CardPanel : Panel
{
    private readonly System.Windows.Forms.Timer _animTimer;
    private long _lastTick;
    private Color _currentBorder = Theme.Border;
    private Color _targetBorder = Theme.Border;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = Theme.Card;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 12;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor
    {
        get => _targetBorder;
        set
        {
            if (_targetBorder == value)
                return;

            _targetBorder = value;
            if (!IsHandleCreated)
            {
                _currentBorder = value;
                return;
            }

            _lastTick = Stopwatch.GetTimestamp();
            _animTimer.Start();
        }
    }

    public CardPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor |
            ControlStyles.UserPaint,
            true);

        BackColor = Color.Transparent;

        _animTimer = new System.Windows.Forms.Timer { Interval = 16 };
        _animTimer.Tick += OnAnimate;
    }

    private void OnAnimate(object? sender, EventArgs e)
    {
        long now = Stopwatch.GetTimestamp();
        float dt = Math.Clamp((now - _lastTick) / (float)Stopwatch.Frequency, 0.001f, 0.05f);
        _lastTick = now;

        float factor = 1f - MathF.Exp(-12f * dt);
        _currentBorder = Theme.Lerp(_currentBorder, _targetBorder, factor);

        int diff = Math.Abs(_currentBorder.R - _targetBorder.R)
                 + Math.Abs(_currentBorder.G - _targetBorder.G)
                 + Math.Abs(_currentBorder.B - _targetBorder.B);

        if (diff <= 2)
        {
            _currentBorder = _targetBorder;
            _animTimer.Stop();
        }

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Theme.RoundedRect(rect, CornerRadius);
        using var fill = new SolidBrush(FillColor);
        using var pen = new Pen(_currentBorder, 1f);

        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(pen, path);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _animTimer.Dispose();
        base.Dispose(disposing);
    }
}
