namespace StopwatchApp.Core;

public enum AlertSource
{
    Realtime,
    Stopwatch,
    Timer,
    TimerCompleted,
}

/// <summary>도달한 알림 하나.</summary>
/// <param name="Source">알림이 발생한 기능.</param>
/// <param name="Point">원점부터 도달한 시점까지의 시간. 확인이 늦었어도 예정된 시점의 값이다.</param>
/// <param name="Instant">Realtime 알림이 예정된 순간. 다른 알림에서는 쓰지 않는다.</param>
/// <param name="Remaining">Timer의 잔여 시간. 다른 알림에서는 0이다.</param>
public sealed record Alert(AlertSource Source, TimeSpan Point, DateTimeOffset Instant = default, TimeSpan Remaining = default);

/// <summary>
/// 세 기능의 알림 시점에 도달했는지 판단한다. 언제 확인하든 놓친 시점을 찾아내므로,
/// 호출하는 쪽은 <see cref="UntilNext"/>에 맞춰 <see cref="TakeDue"/>를 부르기만 하면 된다.
/// </summary>
public sealed class AlertMonitor
{
    // 이보다 크게 어긋나면 사용자가 시계를 바꾼 것으로 본다. 시각 동기화의 작은 보정은 여기에 걸리지 않는다.
    private static readonly TimeSpan ClockJumpThreshold = TimeSpan.FromSeconds(5);

    private readonly TimeProvider _timeProvider;
    private readonly ElapsedClock _stopwatch;
    private readonly CountdownTimer _timer;

    private readonly Channel _realtimeChannel = new();
    private readonly Channel _stopwatchChannel = new();
    private readonly Channel _timerChannel = new();
    private readonly Channel _completionChannel = new();

    private DateTimeOffset _anchor;
    private DateTimeOffset _lastUtc;
    private long _lastTimestamp;

    public AlertMonitor(TimeProvider timeProvider, ElapsedClock stopwatch, CountdownTimer timer)
    {
        _timeProvider = timeProvider;
        _stopwatch = stopwatch;
        _timer = timer;
        _lastUtc = timeProvider.GetUtcNow();
        _lastTimestamp = timeProvider.GetTimestamp();
        SetTimer(null);
    }

    /// <summary>Realtime 알림을 바꾼다. null이면 끈다. 이미 지난 시점은 알리지 않는다.</summary>
    public void SetRealtime(DateTimeOffset anchor, AlertSchedule? schedule)
    {
        _anchor = anchor;
        _realtimeChannel.Set(schedule, _timeProvider.GetUtcNow() - anchor);
    }

    /// <summary>Stopwatch 알림을 바꾼다. null이면 끈다. 이미 지난 시점은 알리지 않는다.</summary>
    public void SetStopwatch(AlertSchedule? schedule) => _stopwatchChannel.Set(schedule, _stopwatch.Elapsed);

    /// <summary>
    /// Timer 알림을 바꾼다. null이면 중간 알림만 끄며 완료 알림은 항상 남는다. 타이머 길이가 바뀌었을 때도 호출해야 한다.
    /// </summary>
    public void SetTimer(AlertSchedule? schedule)
    {
        var elapsed = _timer.Elapsed;
        _timerChannel.Set(schedule, elapsed);
        _completionChannel.Set(AlertSchedule.At([_timer.Duration]), elapsed);
    }

    /// <summary>마지막 확인 이후 도달한 알림을 꺼낸다. 기능마다 최신 한 건만 돌려준다.</summary>
    public IReadOnlyList<Alert> TakeDue()
    {
        var alerts = new List<Alert>();

        var utcNow = _timeProvider.GetUtcNow();
        if (ClockJumped(utcNow)) _realtimeChannel.SkipTo(utcNow - _anchor);
        else if (_realtimeChannel.TakeDue(utcNow - _anchor) is { } realtime)
            alerts.Add(new Alert(AlertSource.Realtime, realtime, _anchor + realtime));

        // 경과 시간이 줄어드는 경우는 초기화뿐이다.
        var stopwatchElapsed = _stopwatch.Elapsed;
        if (stopwatchElapsed < _stopwatchChannel.LastChecked) _stopwatchChannel.SkipTo(TimeSpan.Zero);
        if (_stopwatchChannel.TakeDue(stopwatchElapsed) is { } stopwatch)
            alerts.Add(new Alert(AlertSource.Stopwatch, stopwatch));

        var timerElapsed = _timer.Elapsed;
        if (timerElapsed < _timerChannel.LastChecked)
        {
            _timerChannel.SkipTo(TimeSpan.Zero);
            _completionChannel.SkipTo(TimeSpan.Zero);
        }

        var timer = _timerChannel.TakeDue(timerElapsed);
        if (_completionChannel.TakeDue(timerElapsed) is { } completed)
            alerts.Add(new Alert(AlertSource.TimerCompleted, completed));
        else if (timer is { } point)
            alerts.Add(new Alert(AlertSource.Timer, point, Remaining: _timer.Duration - point));

        return alerts;
    }

    /// <summary>가장 가까운 다음 알림까지 남은 시간. 예정된 알림이 없으면 null.</summary>
    public TimeSpan? UntilNext()
    {
        TimeSpan? nearest = _realtimeChannel.Until(_timeProvider.GetUtcNow() - _anchor);
        if (_stopwatch.IsRunning) nearest = Min(nearest, _stopwatchChannel.Until(_stopwatch.Elapsed));
        if (_timer.IsRunning)
        {
            nearest = Min(nearest, _timerChannel.Until(_timer.Elapsed));
            nearest = Min(nearest, _completionChannel.Until(_timer.Elapsed));
        }

        return nearest;
    }

    // 단조 시계는 절전 시간도 포함해 흐르므로, 절전에서 깨어난 경우는 시계 변경으로 보지 않는다.
    private bool ClockJumped(DateTimeOffset utcNow)
    {
        var timestamp = _timeProvider.GetTimestamp();
        var drift = (utcNow - _lastUtc) - _timeProvider.GetElapsedTime(_lastTimestamp, timestamp);
        _lastUtc = utcNow;
        _lastTimestamp = timestamp;
        return drift.Duration() > ClockJumpThreshold;
    }

    private static TimeSpan? Min(TimeSpan? a, TimeSpan? b) => a is null || b < a ? b ?? a : a;

    /// <summary>알림 일정과 마지막으로 확인한 지점.</summary>
    private sealed class Channel
    {
        private AlertSchedule? _schedule;

        public TimeSpan LastChecked { get; private set; }

        public void Set(AlertSchedule? schedule, TimeSpan now)
        {
            _schedule = schedule;
            LastChecked = now;
        }

        public void SkipTo(TimeSpan now) => LastChecked = now;

        public TimeSpan? TakeDue(TimeSpan now)
        {
            // 시계가 조금 뒤로 보정되어도 확인 지점을 되돌리지 않아 같은 알림이 반복되지 않는다.
            if (now <= LastChecked) return null;
            var due = _schedule?.LatestBetween(LastChecked, now);
            LastChecked = now;
            return due;
        }

        public TimeSpan? Until(TimeSpan now) =>
            _schedule?.NextAfter(now > LastChecked ? now : LastChecked) - now;
    }
}
