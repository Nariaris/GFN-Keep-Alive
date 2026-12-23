using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace GFNKeepAlive.UI.Controls;

internal sealed class StatusIndicator : Control
{
    private readonly System.Windows.Forms.Timer _timer;
    private long _lastTick;
    private float _phase;
    private Color _currentColor = Theme.Muted;
    private Color _targetColor = Theme.Muted;
    private bool _pulse;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float DotDiameter { get; set; } = 10f;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color DotColor
    {
        get => _targetColor;
        set
        {
            if (_targetColor == value)
                return;

            _targetColor = value;
            if (!IsHandleCreated)
            {
                _currentColor = value;
                Invalidate();
                return;
            }

            StartTimer();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Pulse
    {
        get => _pulse;
        set
        {
            if (_pulse == value)
                return;

            _pulse = value;
            _phase = 0f;
            if (IsHandleCreated && _pulse)
                StartTimer();
            Invalidate();
        }
    }

    public StatusIndicator()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor |
            ControlStyles.UserPaint,
            true);

        BackColor = Theme.Card;
        _timer = new System.Windows.Forms.Timer { Interval = 20 };
        _timer.Tick += OnTick;
    }

    private void StartTimer()
    {
        if (!_timer.Enabled)
        {
            _lastTick = Stopwatch.GetTimestamp();
            _timer.Start();
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        long now = Stopwatch.GetTimestamp();
        float dt = Math.Clamp((now - _lastTick) / (float)Stopwatch.Frequency, 0.001f, 0.05f);
        _lastTick = now;

        _currentColor = Theme.Lerp(_currentColor, _targetColor, 1f - MathF.Exp(-14f * dt));
        bool colorSettled =
            Math.Abs(_currentColor.R - _targetColor.R) +
            Math.Abs(_currentColor.G - _targetColor.G) +
            Math.Abs(_currentColor.B - _targetColor.B) <= 2;

        if (colorSettled)
            _currentColor = _targetColor;

        if (_pulse)
            _phase = (_phase + dt * 2.8f) % (MathF.PI * 2f);
        else if (colorSettled)
            _timer.Stop();

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        float cx = Width / 2f;
        float cy = Height / 2f;
        float r = DotDiameter / 2f;

        if (_pulse)
        {
            float breath = (MathF.Sin(_phase) + 1f) * 0.5f;
            float haloR = r + 2.5f + breath * 4.5f;
            int alpha = (int)(78 * (1f - breath * 0.65f));
            using var halo = new SolidBrush(Color.FromArgb(Math.Clamp(alpha, 8, 90), _currentColor));
            e.Graphics.FillEllipse(halo, cx - haloR, cy - haloR, haloR * 2f, haloR * 2f);
        }

        using var core = new SolidBrush(_currentColor);
        e.Graphics.FillEllipse(core, cx - r, cy - r, DotDiameter, DotDiameter);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _timer.Dispose();
        base.Dispose(disposing);
    }
}
