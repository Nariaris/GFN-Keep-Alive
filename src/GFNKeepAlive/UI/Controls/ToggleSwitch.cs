using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace GFNKeepAlive.UI.Controls;

internal sealed class ToggleSwitch : Control
{
    private readonly System.Windows.Forms.Timer _animTimer;
    private long _lastTick;
    private bool _checked;
    private float _thumb;
    private float _hover;
    private bool _hovered;

    public event EventHandler? CheckedChanged;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
                return;

            _checked = value;
            if (!IsHandleCreated)
                _thumb = _checked ? 1f : 0f;
            else
                StartAnim();

            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ToggleSwitch()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);

        BackColor = Theme.Card;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9.3f);
        Cursor = Cursors.Hand;
        Height = 32;

        _animTimer = new System.Windows.Forms.Timer { Interval = 16 };
        _animTimer.Tick += OnAnimate;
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

        float targetThumb = _checked ? 1f : 0f;
        float targetHover = _hovered ? 1f : 0f;

        _thumb = Theme.Damp(_thumb, targetThumb, 20f, dt);
        _hover = Theme.Damp(_hover, targetHover, 16f, dt);

        if (_thumb == targetThumb && _hover == targetHover)
            _animTimer.Stop();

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
        StartAnim();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
            Checked = !Checked;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        if (_hover > 0.01f)
        {
            Color bg = Theme.Lerp(Theme.Card, Theme.RowHover, _hover);
            using var rowPath = Theme.RoundedRect(new RectangleF(0, 0, Width - 1f, Height - 1f), 7f);
            using var rowBrush = new SolidBrush(bg);
            g.FillPath(rowBrush, rowPath);
        }

        const float trackW = 36f;
        const float trackH = 20f;
        float trackX = Width - trackW - 8f;
        float trackY = (Height - trackH) / 2f;

        Color trackColor = Theme.Lerp(Theme.SwitchTrackOff, Theme.Accent, _thumb);
        using (var trackPath = Theme.RoundedRect(new RectangleF(trackX, trackY, trackW, trackH), trackH / 2f))
        using (var trackBrush = new SolidBrush(trackColor))
        {
            g.FillPath(trackBrush, trackPath);
        }

        const float knobSize = 14f;
        float knobY = trackY + (trackH - knobSize) / 2f;
        float knobX = trackX + 3f + _thumb * (trackW - knobSize - 6f);
        using (var knobBrush = new SolidBrush(Color.White))
        {
            g.FillEllipse(knobBrush, knobX, knobY, knobSize, knobSize);
        }

        var textRect = new Rectangle(8, 0, (int)(trackX - 16), Height);
        TextRenderer.DrawText(
            g,
            Text,
            Font,
            textRect,
            ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _animTimer.Dispose();
        base.Dispose(disposing);
    }
}
