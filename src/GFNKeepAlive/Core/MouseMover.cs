using System.Diagnostics;
using GFNKeepAlive.Interop;

namespace GFNKeepAlive.Core;

internal enum MotionStyle
{
    Subtle,
    Natural,
    Lively
}

internal enum MoverState
{
    Stopped,
    Active,
    WaitingForGfn
}

internal readonly record struct StyleSpec(
    double MinDist,
    double MaxDist,
    double MinDur,
    double MaxDur,
    double MinPause,
    double MaxPause,
    double TetherRadius
);

internal sealed class MouseMover : IDisposable
{
    private readonly object _gate = new();
    private CancellationTokenSource? _cts;
    private long _runId;

    private volatile bool _onlyInGfn = true;
    private volatile MotionStyle _style = MotionStyle.Natural;
    private volatile MoverState _state = MoverState.Stopped;

    private long _moves;
    private long _savedTicks;
    private long _segmentStart;
    private bool _timing;
    private bool _disposed;

    public event Action<MoverState>? StateChanged;
    public event Action? MoveCompleted;

    public bool OnlyInGfn
    {
        get => _onlyInGfn;
        set => _onlyInGfn = value;
    }

    public MotionStyle Style
    {
        get => _style;
        set => _style = value;
    }

    public MoverState State => _state;
    public long Moves => Interlocked.Read(ref _moves);

    public bool IsEnabled
    {
        get
        {
            lock (_gate)
                return _cts is { IsCancellationRequested: false };
        }
    }

    public TimeSpan Elapsed
    {
        get
        {
            lock (_gate)
            {
                long ticks = _savedTicks;
                if (_timing)
                {
                    double sec = (Stopwatch.GetTimestamp() - _segmentStart) / (double)Stopwatch.Frequency;
                    ticks += (long)(sec * TimeSpan.TicksPerSecond);
                }
                return TimeSpan.FromTicks(Math.Max(0, ticks));
            }
        }
    }

    public static StyleSpec SpecFor(MotionStyle style) => style switch
    {
        MotionStyle.Subtle => new(24, 72, 0.45, 1.05, 3.0, 7.5, 95),
        MotionStyle.Lively => new(70, 195, 0.38, 0.95, 0.9, 2.6, 210),
        _ => new(42, 130, 0.42, 1.15, 1.8, 4.8, 145)
    };

    public void Start(bool resetStats = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        MoverState next;
        lock (_gate)
        {
            if (_cts is { IsCancellationRequested: false })
                return;

            if (resetStats)
            {
                Interlocked.Exchange(ref _moves, 0);
                _savedTicks = 0;
                _timing = false;
            }

            _cts = new CancellationTokenSource();
            CancellationToken ct = _cts.Token;
            long id = Interlocked.Increment(ref _runId);

            next = CanMove() ? MoverState.Active : MoverState.WaitingForGfn;
            _state = next;
            if (next == MoverState.Active)
            {
                _segmentStart = Stopwatch.GetTimestamp();
                _timing = true;
            }

            _ = Task.Factory.StartNew(() => Loop(ct, id), ct, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        StateChanged?.Invoke(next);
    }

    public void Stop()
    {
        CancellationTokenSource? cts;
        lock (_gate)
        {
            Interlocked.Increment(ref _runId);
            cts = _cts;
            _cts = null;
            PauseClockLocked();
            _state = MoverState.Stopped;
        }

        if (cts != null)
        {
            try { cts.Cancel(); }
            catch { }
            finally { cts.Dispose(); }
        }

        StateChanged?.Invoke(MoverState.Stopped);
    }

    private void Loop(CancellationToken ct, long runId)
    {
        bool raisedTimer = Win32.timeBeginPeriod(1) == 0;
        var rng = new Random();

        double ox = 0;
        double oy = 0;
        double heading = rng.NextDouble() * Math.PI * 2.0;
        bool resuming = _state == MoverState.WaitingForGfn;

        try
        {
            while (!ct.IsCancellationRequested)
            {
                if (!CanMove())
                {
                    if (_state != MoverState.WaitingForGfn)
                    {
                        PauseClock(runId);
                        SetState(MoverState.WaitingForGfn, runId);
                    }

                    ox = 0;
                    oy = 0;
                    resuming = true;

                    if (ct.WaitHandle.WaitOne(140))
                        break;

                    continue;
                }

                if (_state != MoverState.Active)
                {
                    ResumeClock(runId);
                    SetState(MoverState.Active, runId);
                }

                if (resuming)
                {
                    resuming = false;
                    if (!WaitSlice(rng.Next(450, 850), ct))
                        continue;
                }

                StyleSpec spec = SpecFor(_style);
                (double dx, double dy, double angle) = NextTarget(rng, spec, ox, oy, heading);
                heading = angle;

                double dur = Lerp(spec.MinDur, spec.MaxDur, rng.NextDouble());
                if (!MoveAlongCurve(rng, dx, dy, dur, ref ox, ref oy, ct))
                    continue;

                Interlocked.Increment(ref _moves);
                MoveCompleted?.Invoke();

                double pause = Lerp(spec.MinPause, spec.MaxPause, rng.NextDouble());
                if (rng.NextDouble() < 0.18)
                    pause *= Lerp(1.4, 2.0, rng.NextDouble());

                int pauseMs = (int)(pause * 1000.0);

                if (pauseMs > 2400 && rng.NextDouble() < 0.30)
                {
                    int firstHalf = (int)(pauseMs * Lerp(0.35, 0.65, rng.NextDouble()));
                    if (!WaitSlice(firstHalf, ct))
                        continue;

                    double a = rng.NextDouble() * Math.PI * 2.0;
                    double d = Lerp(7.0, 20.0, rng.NextDouble());
                    if (MoveAlongCurve(rng, Math.Cos(a) * d, Math.Sin(a) * d, Lerp(0.25, 0.50, rng.NextDouble()), ref ox, ref oy, ct))
                    {
                        Interlocked.Increment(ref _moves);
                        MoveCompleted?.Invoke();
                    }

                    _ = WaitSlice(Math.Max(300, pauseMs - firstHalf), ct);
                }
                else
                {
                    _ = WaitSlice(pauseMs, ct);
                }
            }
        }
        finally
        {
            PauseClock(runId);
            if (raisedTimer)
                _ = Win32.timeEndPeriod(1);
        }
    }

    internal static (double dx, double dy, double angle) NextTarget(
        Random rng,
        StyleSpec spec,
        double ox,
        double oy,
        double prevAngle)
    {
        double dist = Math.Sqrt(ox * ox + oy * oy);
        double len = Lerp(spec.MinDist, spec.MaxDist, rng.NextDouble());
        double angle;

        if (dist > spec.TetherRadius * 0.45)
        {
            double home = Math.Atan2(-oy, -ox);
            angle = home + (rng.NextDouble() - 0.5) * 1.9;
        }
        else
        {
            double turn = Lerp(0.75, 2.35, rng.NextDouble()) * (rng.Next(2) == 0 ? 1.0 : -1.0);
            angle = prevAngle + turn;
        }

        double dx = Math.Cos(angle) * len;
        double dy = Math.Sin(angle) * len * Lerp(0.55, 0.90, rng.NextDouble());

        double nx = ox + dx;
        double ny = oy + dy;
        double projected = Math.Sqrt(nx * nx + ny * ny);
        if (projected > spec.TetherRadius)
        {
            double scale = spec.TetherRadius / projected;
            dx = nx * scale - ox;
            dy = ny * scale - oy;
            angle = Math.Atan2(dy, dx);
        }

        return (dx, dy, angle);
    }

    private bool MoveAlongCurve(
        Random rng,
        double dx,
        double dy,
        double durationSec,
        ref double ox,
        ref double oy,
        CancellationToken ct)
    {
        double len = Math.Sqrt(dx * dx + dy * dy);
        if (len < 1.5)
            return true;

        double nx = -dy / len;
        double ny = dx / len;

        double s1 = rng.Next(2) == 0 ? 1.0 : -1.0;
        double s2 = rng.NextDouble() < 0.25 ? -s1 : s1;

        double b1 = len * Lerp(0.10, 0.34, rng.NextDouble()) * s1;
        double b2 = len * Lerp(0.10, 0.34, rng.NextDouble()) * s2;

        double p1x = dx * Lerp(0.22, 0.36, rng.NextDouble()) + nx * b1;
        double p1y = dy * Lerp(0.22, 0.36, rng.NextDouble()) + ny * b1;
        double p2x = dx * Lerp(0.64, 0.80, rng.NextDouble()) + nx * b2;
        double p2y = dy * Lerp(0.64, 0.80, rng.NextDouble()) + ny * b2;

        double skew = Lerp(0.85, 1.18, rng.NextDouble());
        double jitterAmp = Lerp(0.35, 1.6, rng.NextDouble());
        double jitterFreq = Lerp(1.4, 3.1, rng.NextDouble());
        double jitterPhase = rng.NextDouble() * Math.PI * 2.0;

        double px = 0, py = 0;
        double remX = 0, remY = 0;
        var sw = Stopwatch.StartNew();

        while (true)
        {
            if (ct.IsCancellationRequested || !CanMove())
                return false;

            double u = Math.Min(1.0, sw.Elapsed.TotalSeconds / durationSec);
            double s = QuinticEase(Math.Pow(u, skew));
            double inv = 1.0 - s;

            double c1 = 3.0 * inv * inv * s;
            double c2 = 3.0 * inv * s * s;
            double c3 = s * s * s;

            double jitter = jitterAmp * Math.Sin(2.0 * Math.PI * jitterFreq * u + jitterPhase) * Math.Sin(Math.PI * u);

            double x = c1 * p1x + c2 * p2x + c3 * dx + nx * jitter;
            double y = c1 * p1y + c2 * p2y + c3 * dy + ny * jitter;

            remX += x - px;
            remY += y - py;
            px = x;
            py = y;

            int ix = (int)Math.Truncate(remX);
            int iy = (int)Math.Truncate(remY);

            if (ix != 0 || iy != 0)
            {
                remX -= ix;
                remY -= iy;
                ox += ix;
                oy += iy;
                _ = Win32.MoveMouseRelative(ix, iy);
            }

            if (u >= 1.0)
            {
                int fx = (int)Math.Round(remX);
                int fy = (int)Math.Round(remY);
                if (fx != 0 || fy != 0)
                {
                    ox += fx;
                    oy += fy;
                    _ = Win32.MoveMouseRelative(fx, fy);
                }
                return true;
            }

            if (ct.WaitHandle.WaitOne(rng.Next(8, 12)))
                return false;
        }
    }

    internal static double QuinticEase(double t)
    {
        double t3 = t * t * t;
        return t3 * (10.0 + t * (-15.0 + 6.0 * t));
    }

    private bool WaitSlice(int ms, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < ms)
        {
            if (ct.IsCancellationRequested || !CanMove())
                return false;

            int left = (int)(ms - sw.ElapsedMilliseconds);
            if (left > 0 && ct.WaitHandle.WaitOne(Math.Min(left, 100)))
                return false;
        }
        return !ct.IsCancellationRequested && CanMove();
    }

    private bool CanMove() => !_onlyInGfn || GfnWindow.IsForeground();

    private void SetState(MoverState next, long runId)
    {
        lock (_gate)
        {
            if (runId != Interlocked.Read(ref _runId) || _state == next)
                return;
            _state = next;
        }
        StateChanged?.Invoke(next);
    }

    private void ResumeClock(long runId)
    {
        lock (_gate)
        {
            if (runId != Interlocked.Read(ref _runId) || _timing)
                return;
            _segmentStart = Stopwatch.GetTimestamp();
            _timing = true;
        }
    }

    private void PauseClock(long runId)
    {
        lock (_gate)
        {
            if (runId != Interlocked.Read(ref _runId))
                return;
            PauseClockLocked();
        }
    }

    private void PauseClockLocked()
    {
        if (!_timing)
            return;

        double sec = (Stopwatch.GetTimestamp() - _segmentStart) / (double)Stopwatch.Frequency;
        _savedTicks += (long)(sec * TimeSpan.TicksPerSecond);
        _timing = false;
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Stop();
    }
}
