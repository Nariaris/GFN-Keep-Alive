using System.Diagnostics;
using GFNKeepAlive.Core;
using GFNKeepAlive.Interop;
using GFNKeepAlive.UI.Controls;

namespace GFNKeepAlive.UI;

internal sealed class MainForm : Form
{
    private readonly AppSettings _settings;
    private readonly MouseMover _mover = new();
    private readonly HotkeyHook _hotkey = new(Win32.VK_F8);
    private readonly ChimePlayer _chime = new();

    private readonly Icon _iconIdle;
    private readonly Icon _iconActive;
    private readonly Icon _iconWaiting;

    private readonly NotifyIcon _tray;
    private readonly ToolStripMenuItem _trayToggleItem;
    private readonly System.Windows.Forms.Timer _pollTimer;
    private readonly System.Windows.Forms.Timer _fadeTimer;

    private readonly CardPanel _heroCard;
    private readonly StatusIndicator _gfnDot;
    private readonly Label _gfnLabel;
    private readonly StatusIndicator _heroDot;
    private readonly Label _heroState;
    private readonly Label _heroDetail;
    private readonly Label _elapsedValue;
    private readonly Label _movesValue;

    private readonly SegmentedBar _styleBar;
    private readonly Label _styleHint;
    private readonly ToggleSwitch _onlyGfnToggle;
    private readonly ToggleSwitch _chimeToggle;
    private readonly ToggleSwitch _topMostToggle;
    private readonly ActionButton _toggleBtn;
    private readonly ActionButton _trayBtn;

    private GfnStatus _gfnStatus = GfnStatus.NotRunning;
    private int _bgPollTicks;
    private bool _trayNotified;
    private long _fadeStart;

    public MainForm()
    {
        _settings = AppSettings.Load();

        _iconIdle = TrayIcons.Create(Theme.Muted, false);
        _iconActive = TrayIcons.Create(Theme.Accent, true);
        _iconWaiting = TrayIcons.Create(Theme.Amber, true);

        Text = "GFN KeepAlive";
        Icon = _iconIdle;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9.5f);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(416, 520);
        DoubleBuffered = true;

        var title = new Label
        {
            Text = "GFN KeepAlive",
            Font = new Font("Segoe UI Semibold", 14.5f, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(20, 18)
        };
        Controls.Add(title);

        var gfnPill = new CardPanel
        {
            Location = new Point(230, 18),
            Size = new Size(166, 30),
            FillColor = Theme.Card,
            BorderColor = Theme.Border,
            CornerRadius = 15
        };
        _gfnDot = new StatusIndicator
        {
            Location = new Point(8, 7),
            Size = new Size(16, 16),
            DotDiameter = 8f,
            DotColor = Theme.Muted
        };
        _gfnLabel = new Label
        {
            Text = "GFN: Not detected",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Theme.TextDim,
            BackColor = Theme.Card,
            AutoSize = false,
            Size = new Size(134, 20),
            Location = new Point(26, 5),
            TextAlign = ContentAlignment.MiddleLeft
        };
        gfnPill.Controls.Add(_gfnDot);
        gfnPill.Controls.Add(_gfnLabel);
        Controls.Add(gfnPill);

        _heroCard = new CardPanel
        {
            Location = new Point(20, 62),
            Size = new Size(376, 136),
            FillColor = Theme.Card,
            BorderColor = Theme.Border,
            CornerRadius = 12
        };

        _heroDot = new StatusIndicator
        {
            Location = new Point(16, 17),
            Size = new Size(24, 24),
            DotDiameter = 12f,
            DotColor = Theme.Muted
        };
        _heroState = new Label
        {
            Text = "IDLE",
            Font = new Font("Segoe UI Semibold", 14f, FontStyle.Bold),
            ForeColor = Theme.Text,
            BackColor = Theme.Card,
            AutoSize = true,
            Location = new Point(46, 16)
        };
        _heroDetail = new Label
        {
            Text = "Focus GeForce NOW and press F8 to start.",
            Font = new Font("Segoe UI", 9f),
            ForeColor = Theme.TextDim,
            BackColor = Theme.Card,
            AutoSize = false,
            Size = new Size(336, 36),
            Location = new Point(20, 48)
        };

        var heroDivider = new Panel
        {
            BackColor = Theme.Divider,
            Location = new Point(20, 92),
            Size = new Size(336, 1)
        };

        var elapsedLabel = new Label
        {
            Text = "Active time",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Theme.TextDim,
            BackColor = Theme.Card,
            AutoSize = true,
            Location = new Point(20, 105)
        };
        _elapsedValue = new Label
        {
            Text = "00:00:00",
            Font = new Font("Consolas", 10f, FontStyle.Bold),
            ForeColor = Theme.Text,
            BackColor = Theme.Card,
            AutoSize = true,
            Location = new Point(96, 104)
        };

        var movesLabel = new Label
        {
            Text = "Moves",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Theme.TextDim,
            BackColor = Theme.Card,
            AutoSize = true,
            Location = new Point(252, 105)
        };
        _movesValue = new Label
        {
            Text = "0",
            Font = new Font("Consolas", 10f, FontStyle.Bold),
            ForeColor = Theme.Text,
            BackColor = Theme.Card,
            AutoSize = true,
            Location = new Point(298, 104)
        };

        _heroCard.Controls.AddRange(
        [
            _heroDot, _heroState, _heroDetail, heroDivider,
            elapsedLabel, _elapsedValue, movesLabel, _movesValue
        ]);
        Controls.Add(_heroCard);

        var settingsCard = new CardPanel
        {
            Location = new Point(20, 212),
            Size = new Size(376, 218),
            FillColor = Theme.Card,
            BorderColor = Theme.Border,
            CornerRadius = 12
        };

        var styleHeader = new Label
        {
            Text = "Movement Style",
            Font = new Font("Segoe UI Semibold", 9.3f, FontStyle.Bold),
            ForeColor = Theme.Text,
            BackColor = Theme.Card,
            AutoSize = true,
            Location = new Point(18, 14)
        };

        _styleBar = new SegmentedBar(["Subtle", "Natural", "Lively"])
        {
            Location = new Point(18, 38),
            Size = new Size(340, 36)
        };
        _styleBar.SelectedIndexChanged += (_, _) => OnStyleChanged();

        _styleHint = new Label
        {
            Font = new Font("Segoe UI", 8.4f),
            ForeColor = Theme.TextDim,
            BackColor = Theme.Card,
            AutoSize = false,
            Size = new Size(340, 18),
            Location = new Point(18, 80)
        };

        var settingsDivider = new Panel
        {
            BackColor = Theme.Divider,
            Location = new Point(18, 104),
            Size = new Size(340, 1)
        };

        _onlyGfnToggle = new ToggleSwitch
        {
            Text = "Only active in GeForce NOW",
            Location = new Point(10, 111),
            Size = new Size(356, 31),
            Checked = _settings.OnlyInGfn
        };
        _onlyGfnToggle.CheckedChanged += (_, _) =>
        {
            _mover.OnlyInGfn = _onlyGfnToggle.Checked;
            _settings.OnlyInGfn = _onlyGfnToggle.Checked;
            _settings.Save();
            RefreshStateUi();
        };

        _chimeToggle = new ToggleSwitch
        {
            Text = "Play toggle chime on F8",
            Location = new Point(10, 144),
            Size = new Size(356, 31),
            Checked = _settings.PlayChime
        };
        _chimeToggle.CheckedChanged += (_, _) =>
        {
            _settings.PlayChime = _chimeToggle.Checked;
            _settings.Save();
        };

        _topMostToggle = new ToggleSwitch
        {
            Text = "Always on top",
            Location = new Point(10, 177),
            Size = new Size(356, 31),
            Checked = _settings.AlwaysOnTop
        };
        _topMostToggle.CheckedChanged += (_, _) =>
        {
            TopMost = _topMostToggle.Checked;
            _settings.AlwaysOnTop = _topMostToggle.Checked;
            _settings.Save();
        };

        settingsCard.Controls.AddRange(
        [
            styleHeader, _styleBar, _styleHint, settingsDivider,
            _onlyGfnToggle, _chimeToggle, _topMostToggle
        ]);
        Controls.Add(settingsCard);

        _toggleBtn = new ActionButton
        {
            Text = "Start (F8)",
            Location = new Point(20, 444),
            Size = new Size(248, 42)
        };
        _toggleBtn.SetPalette(Theme.Accent, Theme.AccentHover, Theme.AccentPressed, Theme.DarkOnAccent, Color.Transparent);
        _toggleBtn.Click += (_, _) => ToggleManual();

        _trayBtn = new ActionButton
        {
            Text = "Hide to Tray",
            Location = new Point(278, 444),
            Size = new Size(118, 42),
            Font = new Font("Segoe UI", 9.3f)
        };
        _trayBtn.SetPalette(Theme.SecondaryBg, Theme.SecondaryHover, Theme.SecondaryPressed, Theme.Text, Theme.Border);
        _trayBtn.Click += (_, _) => HideToTray();

        Controls.Add(_toggleBtn);
        Controls.Add(_trayBtn);

        var footer = new Label
        {
            Text = "F8 toggles in GFN  •  Relative mouse motion only (no clicks)",
            Font = new Font("Segoe UI", 8.2f),
            ForeColor = Theme.TextDim,
            AutoSize = false,
            Size = new Size(376, 18),
            Location = new Point(20, 494),
            TextAlign = ContentAlignment.MiddleCenter
        };
        Controls.Add(footer);

        var menu = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer(),
            ShowImageMargin = false,
            Font = new Font("Segoe UI", 9f)
        };
        _trayToggleItem = new ToolStripMenuItem("Start (F8)", null, (_, _) => ToggleManual());
        menu.Items.Add(new ToolStripMenuItem("Open", null, (_, _) => RestoreFromTray()));
        menu.Items.Add(_trayToggleItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Quit", null, (_, _) => Close()));

        _tray = new NotifyIcon
        {
            Icon = _iconIdle,
            Text = "GFN KeepAlive — Idle",
            ContextMenuStrip = menu,
            Visible = true
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                RestoreFromTray();
        };

        _pollTimer = new System.Windows.Forms.Timer { Interval = 250 };
        _pollTimer.Tick += (_, _) => OnPollTick();

        _fadeTimer = new System.Windows.Forms.Timer { Interval = 16 };
        _fadeTimer.Tick += (_, _) => OnFadeTick();

        _mover.OnlyInGfn = _settings.OnlyInGfn;
        _mover.Style = _settings.Style;
        TopMost = _settings.AlwaysOnTop;
        _styleBar.SelectedIndex = (int)_settings.Style;
        UpdateStyleHint(_settings.Style);

        _mover.StateChanged += _ => OnUi(RefreshStateUi);
        _mover.MoveCompleted += () => OnUi(RefreshStats);
        _hotkey.Pressed += () => OnUi(OnHotkeyPressed);

        RefreshStateUi();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Win32.ApplyDarkWindowChrome(Handle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        try
        {
            _hotkey.Install();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Could not register global F8 hotkey:\n{ex.Message}",
                "GFN KeepAlive",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        RefreshGfnBadge(scanBackground: true);
        _pollTimer.Start();
        BeginFadeIn();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _fadeTimer.Stop();
        _pollTimer.Stop();
        _hotkey.Dispose();
        _mover.Dispose();
        _chime.Dispose();

        _tray.Visible = false;
        _tray.Dispose();

        _iconIdle.Dispose();
        _iconActive.Dispose();
        _iconWaiting.Dispose();

        base.OnFormClosing(e);
    }

    private void OnHotkeyPressed()
    {
        if (_mover.IsEnabled)
        {
            _mover.Stop();
            if (_chimeToggle.Checked)
                _chime.PlayOff();
            RefreshStateUi();
            return;
        }

        if (_onlyGfnToggle.Checked && !GfnWindow.IsForeground())
            return;

        _mover.OnlyInGfn = _onlyGfnToggle.Checked;
        _mover.Start();
        if (_chimeToggle.Checked)
            _chime.PlayOn();

        RefreshStateUi();
    }

    private void ToggleManual()
    {
        if (_mover.IsEnabled)
        {
            _mover.Stop();
            if (_chimeToggle.Checked)
                _chime.PlayOff();
        }
        else
        {
            _mover.OnlyInGfn = _onlyGfnToggle.Checked;
            _mover.Start();
            if (_chimeToggle.Checked)
                _chime.PlayOn();
        }

        RefreshStateUi();
    }

    private void OnStyleChanged()
    {
        var style = (MotionStyle)_styleBar.SelectedIndex;
        _mover.Style = style;
        _settings.Style = style;
        _settings.Save();
        UpdateStyleHint(style);
    }

    private void UpdateStyleHint(MotionStyle style)
    {
        _styleHint.Text = style switch
        {
            MotionStyle.Subtle => "Small arcs with longer pauses (3–7.5 s).",
            MotionStyle.Lively => "Wider motion with shorter pauses (1–2.5 s).",
            _ => "Balanced curved paths and human-like pauses (2–5 s)."
        };
    }

    private void OnPollTick()
    {
        RefreshStats();

        if (++_bgPollTicks >= 8)
        {
            _bgPollTicks = 0;
            RefreshGfnBadge(scanBackground: true);
        }
        else
        {
            RefreshGfnBadge(scanBackground: false);
        }
    }

    private void RefreshGfnBadge(bool scanBackground)
    {
        GfnStatus status;
        if (GfnWindow.IsForeground())
        {
            status = GfnStatus.Focused;
        }
        else if (scanBackground)
        {
            status = GfnWindow.IsRunningInBackground() ? GfnStatus.Background : GfnStatus.NotRunning;
        }
        else
        {
            status = _gfnStatus == GfnStatus.Focused ? GfnStatus.Background : _gfnStatus;
        }

        _gfnStatus = status;

        switch (status)
        {
            case GfnStatus.Focused:
                _gfnDot.DotColor = Theme.Accent;
                _gfnDot.Pulse = true;
                _gfnLabel.Text = "GFN: Focused";
                _gfnLabel.ForeColor = Theme.Text;
                break;

            case GfnStatus.Background:
                _gfnDot.DotColor = Theme.Blue;
                _gfnDot.Pulse = false;
                _gfnLabel.Text = "GFN: Background";
                _gfnLabel.ForeColor = Theme.Text;
                break;

            default:
                _gfnDot.DotColor = Theme.Muted;
                _gfnDot.Pulse = false;
                _gfnLabel.Text = "GFN: Not detected";
                _gfnLabel.ForeColor = Theme.TextDim;
                break;
        }
    }

    private void RefreshStateUi()
    {
        bool enabled = _mover.IsEnabled;
        MoverState state = _mover.State;

        if (!enabled || state == MoverState.Stopped)
        {
            _heroCard.BorderColor = Theme.Border;
            _heroDot.DotColor = Theme.Muted;
            _heroDot.Pulse = false;
            _heroState.Text = "IDLE";
            _heroState.ForeColor = Theme.Text;
            _heroDetail.Text = _onlyGfnToggle.Checked
                ? "Focus GeForce NOW and press F8 to start."
                : "Press F8 in any window or click Start below.";

            _toggleBtn.Text = "Start (F8)";
            _toggleBtn.SetPalette(Theme.Accent, Theme.AccentHover, Theme.AccentPressed, Theme.DarkOnAccent, Color.Transparent);
            _trayToggleItem.Text = "Start (F8)";

            Icon = _iconIdle;
            _tray.Icon = _iconIdle;
            _tray.Text = "GFN KeepAlive — Idle";
        }
        else if (state == MoverState.WaitingForGfn)
        {
            _heroCard.BorderColor = Theme.AmberSoftBorder;
            _heroDot.DotColor = Theme.Amber;
            _heroDot.Pulse = true;
            _heroState.Text = "WAITING FOR GFN";
            _heroState.ForeColor = Theme.Amber;
            _heroDetail.Text = "Switch to GeForce NOW — movement starts automatically. Press F8 to stop.";

            _toggleBtn.Text = "Stop (F8)";
            _toggleBtn.SetPalette(Theme.Danger, Theme.DangerHover, Theme.DangerPressed, Theme.Text, Color.Transparent);
            _trayToggleItem.Text = "Stop (F8)";

            Icon = _iconWaiting;
            _tray.Icon = _iconWaiting;
            _tray.Text = "GFN KeepAlive — Waiting for GFN";
        }
        else
        {
            _heroCard.BorderColor = Theme.AccentSoftBorder;
            _heroDot.DotColor = Theme.Accent;
            _heroDot.Pulse = true;
            _heroState.Text = "ACTIVE";
            _heroState.ForeColor = Theme.Accent;
            _heroDetail.Text = "Natural mouse motion is running. Press F8 anytime to stop.";

            _toggleBtn.Text = "Stop (F8)";
            _toggleBtn.SetPalette(Theme.Danger, Theme.DangerHover, Theme.DangerPressed, Theme.Text, Color.Transparent);
            _trayToggleItem.Text = "Stop (F8)";

            Icon = _iconActive;
            _tray.Icon = _iconActive;
            _tray.Text = "GFN KeepAlive — Active";
        }

        RefreshStats();
    }

    private void RefreshStats()
    {
        TimeSpan t = _mover.Elapsed;
        _elapsedValue.Text = $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
        _movesValue.Text = _mover.Moves.ToString();
    }

    private void HideToTray()
    {
        Hide();
        if (!_trayNotified)
        {
            _trayNotified = true;
            _tray.ShowBalloonTip(
                2000,
                "GFN KeepAlive",
                "Running in the system tray. Press F8 inside GeForce NOW to toggle.",
                ToolTipIcon.Info);
        }
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        BeginFadeIn();
    }

    private void BeginFadeIn()
    {
        if (!ShowInTaskbar)
            return;

        Opacity = 0.0;
        _fadeStart = Stopwatch.GetTimestamp();
        _fadeTimer.Start();
    }

    private void OnFadeTick()
    {
        double elapsed = (Stopwatch.GetTimestamp() - _fadeStart) / (double)Stopwatch.Frequency;
        double progress = Math.Clamp(elapsed / 0.14, 0.0, 1.0);
        // Cubic ease-out
        double eased = 1.0 - Math.Pow(1.0 - progress, 3.0);
        Opacity = eased;

        if (progress >= 1.0)
        {
            Opacity = 1.0;
            _fadeTimer.Stop();
        }
    }

    private void OnUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated)
            return;

        if (InvokeRequired)
        {
            try { BeginInvoke(action); }
            catch { }
        }
        else
        {
            action();
        }
    }
}
