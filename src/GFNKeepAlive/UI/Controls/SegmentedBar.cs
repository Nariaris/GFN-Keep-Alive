using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace GFNKeepAlive.UI.Controls;

internal sealed class SegmentedBar : Control
{
    private readonly string[] _items;
    private readonly System.Windows.Forms.Timer _animTimer;
    private long _lastTick;
    private int _selectedIndex;
    private int _hoverIndex = -1;
    private float _indicatorPos;

    public event EventHandler? SelectedIndexChanged;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            int clamped = Math.Clamp(value, 0, _items.Length - 1);
            if (_selectedIndex == clamped)
                return;

            _selectedIndex = clamped;
            if (!IsHandleCreated)
            {
                _indicatorPos = clamped;
            }
            else
            {
                _lastTick = Stopwatch.GetTimestamp();
                _animTimer.Start();
            }

            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public SegmentedBar(string[] items)
    {
        _items = items;

        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);

        BackColor = Theme.Card;
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI Semibold", 9f);
        Height = 36;

        _animTimer = new System.Windows.Forms.Timer { Interval = 16 };
        _animTimer.Tick += OnAnimate;
    }

    private void OnAnimate(object? sender, EventArgs e)
    {
        long now = Stopwatch.GetTimestamp();
        float dt = Math.Clamp((now - _lastTick) / (float)Stopwatch.Frequency, 0.001f, 0.05f);
        _lastTick = now;

        _indicatorPos = Theme.Damp(_indicatorPos, _selectedIndex, 18f, dt);
        if (MathF.Abs(_indicatorPos - _selectedIndex) < 0.002f)
        {
            _indicatorPos = _selectedIndex;
            _animTimer.Stop();
        }

        Invalidate();
    }

    private int HitIndex(int x)
    {
        if (_items.Length == 0 || Width <= 0)
            return -1;

        float segW = (Width - 6f) / _items.Length;
        return Math.Clamp((int)((x - 3f) / segW), 0, _items.Length - 1);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int idx = HitIndex(e.X);
        if (idx != _hoverIndex)
        {
            _hoverIndex = idx;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex != -1)
        {
            _hoverIndex = -1;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            int idx = HitIndex(e.X);
            if (idx >= 0)
                SelectedIndex = idx;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        const float pad = 3f;
        var trackRect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using (var trackPath = Theme.RoundedRect(trackRect, 9f))
        using (var trackBg = new SolidBrush(Theme.CardInset))
        using (var trackBorder = new Pen(Theme.Border, 1f))
        {
            g.FillPath(trackBg, trackPath);
            g.DrawPath(trackBorder, trackPath);
        }

        float segW = (Width - pad * 2f) / _items.Length;
        float pillH = Height - pad * 2f;

        if (_hoverIndex >= 0 && _hoverIndex != _selectedIndex)
        {
            var hoverRect = new RectangleF(pad + _hoverIndex * segW + 1f, pad + 1f, segW - 2f, pillH - 2f);
            using var hoverPath = Theme.RoundedRect(hoverRect, 6.5f);
            using var hoverBrush = new SolidBrush(Theme.RowHover);
            g.FillPath(hoverBrush, hoverPath);
        }

        var pillRect = new RectangleF(pad + _indicatorPos * segW, pad, segW, pillH);
        using (var pillPath = Theme.RoundedRect(pillRect, 7f))
        using (var pillFill = new SolidBrush(Theme.AccentSoftFill))
        using (var pillBorder = new Pen(Theme.AccentSoftBorder, 1f))
        {
            g.FillPath(pillFill, pillPath);
            g.DrawPath(pillBorder, pillPath);
        }

        for (int i = 0; i < _items.Length; i++)
        {
            var cell = new Rectangle((int)(pad + i * segW), (int)pad, (int)segW, (int)pillH);
            float proximity = Math.Clamp(1f - MathF.Abs(_indicatorPos - i), 0f, 1f);
            Color baseText = i == _hoverIndex ? Theme.Text : Theme.TextDim;
            Color textColor = Theme.Lerp(baseText, Theme.AccentSoftText, proximity);

            TextRenderer.DrawText(
                g,
                _items[i],
                Font,
                cell,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _animTimer.Dispose();
        base.Dispose(disposing);
    }
}
