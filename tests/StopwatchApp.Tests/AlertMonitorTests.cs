using StopwatchApp.Core;

namespace StopwatchApp.Tests;

public class AlertMonitorTests
{
    private readonly ManualTimeProvider _time = new();
    private readonly ElapsedClock _stopwatch;
    private readonly CountdownTimer _timer;
    private readonly AlertMonitor _monitor;

    public AlertMonitorTests()
    {
        _stopwatch = new ElapsedClock(_time);
        _timer = new CountdownTimer(_time, Minutes(10));
        _monitor = new AlertMonitor(_time, _stopwatch, _timer);
    }

    [Fact]
    public void NothingConfiguredOrRunning_HasNothingToWaitFor()
    {
        _time.Advance(Minutes(60));

        Assert.Empty(_monitor.TakeDue());
        Assert.Null(_monitor.UntilNext());
    }

    [Fact]
    public void Stopwatch_AlertsOncePerPointWithScheduledValue()
    {
        _monitor.SetStopwatch(AlertSchedule.Every(Minutes(5)));
        _stopwatch.Start();
        Assert.Equal(Minutes(5), _monitor.UntilNext());

        _time.Advance(Minutes(5) + TimeSpan.FromMilliseconds(30));

        Assert.Equal([new Alert(AlertSource.Stopwatch, Minutes(5))], _monitor.TakeDue());
        Assert.Empty(_monitor.TakeDue());
        Assert.Equal(Minutes(5) - TimeSpan.FromMilliseconds(30), _monitor.UntilNext());
    }

    [Fact]
    public void Stopwatch_PausedTimeDelaysAlert()
    {
        _monitor.SetStopwatch(AlertSchedule.Every(Minutes(5)));
        _stopwatch.Start();
        _time.Advance(Minutes(4));
        _stopwatch.Pause();
        _time.Advance(Minutes(30));
        Assert.Empty(_monitor.TakeDue());
        Assert.Null(_monitor.UntilNext());

        _stopwatch.Start();

        Assert.Equal(Minutes(1), _monitor.UntilNext());
        _time.Advance(Minutes(1));
        Assert.Single(_monitor.TakeDue());
    }

    [Fact]
    public void Stopwatch_AfterReset_AlertsAgainFromStart()
    {
        _monitor.SetStopwatch(AlertSchedule.Every(Minutes(5)));
        _stopwatch.Start();
        _time.Advance(Minutes(7));
        Assert.Single(_monitor.TakeDue());
        _stopwatch.Reset();
        Assert.Empty(_monitor.TakeDue());

        _stopwatch.Start();
        _time.Advance(Minutes(5));

        Assert.Equal([new Alert(AlertSource.Stopwatch, Minutes(5))], _monitor.TakeDue());
    }

    [Fact]
    public void Stopwatch_ChangingScheduleWhileRunning_SkipsPassedPoints()
    {
        _stopwatch.Start();
        _time.Advance(Minutes(7));
        _monitor.SetStopwatch(AlertSchedule.At([Minutes(3), Minutes(8)]));
        Assert.Empty(_monitor.TakeDue());

        _time.Advance(Minutes(1));

        Assert.Equal([new Alert(AlertSource.Stopwatch, Minutes(8))], _monitor.TakeDue());
    }

    [Fact]
    public void Timer_CompletionAlertsEvenWhenAlertsAreOff()
    {
        _timer.Start();
        Assert.Equal(Minutes(10), _monitor.UntilNext());
        _time.Advance(Minutes(10));

        Assert.Equal([new Alert(AlertSource.TimerCompleted, Minutes(10))], _monitor.TakeDue());
        _time.Advance(Minutes(10));
        Assert.Empty(_monitor.TakeDue());
        Assert.Null(_monitor.UntilNext());
    }

    [Fact]
    public void Timer_PointCarriesElapsedAndRemaining()
    {
        _monitor.SetTimer(AlertSchedule.AtRemaining([Minutes(1)], _timer.Duration));
        _timer.Start();
        _time.Advance(Minutes(9));

        Assert.Equal([new Alert(AlertSource.Timer, Minutes(9), Remaining: Minutes(1))], _monitor.TakeDue());
    }

    [Fact]
    public void Timer_MissedPointAndCompletion_ReportsOnlyCompletion()
    {
        _monitor.SetTimer(AlertSchedule.Every(Minutes(1), _timer.Duration));
        _timer.Start();
        _time.Advance(Minutes(60));

        Assert.Equal([new Alert(AlertSource.TimerCompleted, Minutes(10))], _monitor.TakeDue());
        Assert.Empty(_monitor.TakeDue());
    }

    [Fact]
    public void Timer_RestartWithNewDuration_CompletesAgain()
    {
        _timer.Start();
        _time.Advance(Minutes(10));
        Assert.Single(_monitor.TakeDue());

        _timer.Reset();
        _monitor.TakeDue();
        _timer.Duration = Minutes(2);
        _monitor.SetTimer(null);
        _timer.Start();
        _time.Advance(Minutes(2));

        Assert.Equal([new Alert(AlertSource.TimerCompleted, Minutes(2))], _monitor.TakeDue());
    }

    [Fact]
    public void Timer_RestartWithSameDuration_CompletesAgain()
    {
        _timer.Start();
        _time.Advance(Minutes(10));
        Assert.Single(_monitor.TakeDue());

        _timer.Reset();
        _monitor.TakeDue();
        _timer.Start();
        _monitor.TakeDue();
        _time.Advance(Minutes(10));

        Assert.Single(_monitor.TakeDue());
    }

    [Fact]
    public void Realtime_PastAnchor_AlertsOnGrid()
    {
        var anchor = _time.UtcNow - Minutes(40);
        _monitor.SetRealtime(anchor, AlertSchedule.Every(Minutes(25)));
        Assert.Empty(_monitor.TakeDue());
        Assert.Equal(Minutes(10), _monitor.UntilNext());

        _time.Advance(Minutes(10));

        Assert.Equal([new Alert(AlertSource.Realtime, Minutes(50), anchor + Minutes(50))], _monitor.TakeDue());
    }

    [Fact]
    public void Realtime_FutureAnchor_AlertsAtAnchorItself()
    {
        var anchor = _time.UtcNow + Minutes(3);
        _monitor.SetRealtime(anchor, AlertSchedule.Every(Minutes(25)));
        Assert.Equal(Minutes(3), _monitor.UntilNext());

        _time.Advance(Minutes(3));

        Assert.Equal([new Alert(AlertSource.Realtime, TimeSpan.Zero, anchor)], _monitor.TakeDue());
    }

    [Fact]
    public void Realtime_AfterSleep_ReportsOnlyLatest()
    {
        var anchor = _time.UtcNow;
        _monitor.SetRealtime(anchor, AlertSchedule.Every(Minutes(10)));

        // 절전 중에는 단조 시계와 시스템 시각이 함께 흐른다.
        _time.Advance(Minutes(65));

        Assert.Equal([new Alert(AlertSource.Realtime, Minutes(60), anchor + Minutes(60))], _monitor.TakeDue());
        Assert.Empty(_monitor.TakeDue());
    }

    [Theory]
    [InlineData(180)]
    [InlineData(-180)]
    public void Realtime_ClockChangedByUser_SkipsPassedPointsAndFollowsNewTime(int minutes)
    {
        _monitor.SetRealtime(_time.UtcNow, AlertSchedule.Every(Minutes(10)));
        _time.Advance(Minutes(4));
        _monitor.TakeDue();
        _time.UtcNow += Minutes(minutes);

        Assert.Empty(_monitor.TakeDue());
        if (minutes > 0) Assert.Equal(Minutes(6), _monitor.UntilNext());
        else Assert.Equal(Minutes(176), _monitor.UntilNext());
    }

    [Fact]
    public void Realtime_SmallClockCorrectionBackwards_DoesNotRepeatAlert()
    {
        _monitor.SetRealtime(_time.UtcNow, AlertSchedule.Every(Minutes(10)));
        _time.Advance(Minutes(10));
        Assert.Single(_monitor.TakeDue());

        _time.UtcNow -= TimeSpan.FromSeconds(1);
        Assert.Empty(_monitor.TakeDue());
        Assert.Equal(Minutes(10) + TimeSpan.FromSeconds(1), _monitor.UntilNext());
        _time.Advance(TimeSpan.FromSeconds(1));

        Assert.Empty(_monitor.TakeDue());
    }

    [Fact]
    public void ClockChange_DoesNotAffectStopwatchAndTimer()
    {
        _monitor.SetStopwatch(AlertSchedule.Every(Minutes(5)));
        _stopwatch.Start();
        _timer.Start();
        _time.UtcNow += TimeSpan.FromHours(5);

        Assert.Empty(_monitor.TakeDue());
        Assert.Equal(Minutes(5), _monitor.UntilNext());
    }

    [Fact]
    public void AllSourcesAtOnce_AreReturnedTogether()
    {
        _monitor.SetRealtime(_time.UtcNow, AlertSchedule.Every(Minutes(10)));
        _monitor.SetStopwatch(AlertSchedule.Every(Minutes(10)));
        _stopwatch.Start();
        _timer.Start();
        _time.Advance(Minutes(10));

        Assert.Equal(
            [AlertSource.Realtime, AlertSource.Stopwatch, AlertSource.TimerCompleted],
            _monitor.TakeDue().Select(alert => alert.Source));
    }

    private static TimeSpan Minutes(double minutes) => TimeSpan.FromMinutes(minutes);
}
