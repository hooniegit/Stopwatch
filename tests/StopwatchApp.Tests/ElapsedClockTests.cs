using StopwatchApp.Core;

namespace StopwatchApp.Tests;

public class ElapsedClockTests
{
    private readonly ManualTimeProvider _time = new();
    private readonly ElapsedClock _clock;

    public ElapsedClockTests() => _clock = new ElapsedClock(_time);

    [Fact]
    public void BeforeStart_StaysAtZero()
    {
        _time.Advance(TimeSpan.FromMinutes(1));

        Assert.False(_clock.IsRunning);
        Assert.Equal(TimeSpan.Zero, _clock.Elapsed);
    }

    [Fact]
    public void PausedTime_IsNotCounted()
    {
        _clock.Start();
        _time.Advance(TimeSpan.FromSeconds(3));
        _clock.Pause();
        _time.Advance(TimeSpan.FromHours(1));
        Assert.Equal(TimeSpan.FromSeconds(3), _clock.Elapsed);

        _clock.Start();
        _time.Advance(TimeSpan.FromSeconds(4));

        Assert.True(_clock.IsRunning);
        Assert.Equal(TimeSpan.FromSeconds(7), _clock.Elapsed);
    }

    [Fact]
    public void RepeatedStartAndPause_DoNotChangeElapsed()
    {
        _clock.Start();
        _time.Advance(TimeSpan.FromSeconds(2));
        _clock.Start();
        _time.Advance(TimeSpan.FromSeconds(2));
        _clock.Pause();
        _time.Advance(TimeSpan.FromSeconds(2));
        _clock.Pause();

        Assert.Equal(TimeSpan.FromSeconds(4), _clock.Elapsed);
    }

    [Fact]
    public void ManyPauses_DoNotAccumulateError()
    {
        var step = TimeSpan.FromTicks(1_234_567);
        for (var i = 0; i < 10_000; i++)
        {
            _clock.Start();
            _time.Advance(step);
            _clock.Pause();
        }

        Assert.Equal(step * 10_000, _clock.Elapsed);
    }

    [Fact]
    public void Reset_WhileRunning_StopsAtZeroAndCanRestart()
    {
        _clock.Start();
        _time.Advance(TimeSpan.FromSeconds(5));
        _clock.Reset();
        _time.Advance(TimeSpan.FromSeconds(5));
        Assert.False(_clock.IsRunning);
        Assert.Equal(TimeSpan.Zero, _clock.Elapsed);

        _clock.Start();
        _time.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(TimeSpan.FromSeconds(1), _clock.Elapsed);
    }

    [Fact]
    public void SystemTimeProvider_MeasuresRealTime()
    {
        var clock = new ElapsedClock(TimeProvider.System);
        clock.Start();
        Thread.Sleep(50);
        clock.Pause();

        // 상한은 테스트 PC 부하를 고려해 단위 오류만 잡을 만큼 넉넉하게 둔다.
        Assert.InRange(clock.Elapsed, TimeSpan.FromMilliseconds(40), TimeSpan.FromSeconds(5));
    }
}
