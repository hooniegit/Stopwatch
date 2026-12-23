using StopwatchApp.Core;

namespace StopwatchApp.Tests;

public class CountdownTimerTests
{
    private static readonly TimeSpan Duration = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan OneTick = TimeSpan.FromTicks(1);

    private readonly ManualTimeProvider _time = new();
    private readonly CountdownTimer _timer;

    public CountdownTimerTests() => _timer = new CountdownTimer(_time, Duration);

    [Fact]
    public void Initially_FullDurationRemains()
    {
        Assert.False(_timer.HasStarted);
        Assert.False(_timer.IsRunning);
        Assert.False(_timer.IsCompleted);
        Assert.Equal(Duration, _timer.Remaining);
    }

    [Fact]
    public void Completion_HappensExactlyAtDuration()
    {
        _timer.Start();
        _time.Advance(Duration - OneTick);
        Assert.True(_timer.IsRunning);
        Assert.False(_timer.IsCompleted);
        Assert.Equal(OneTick, _timer.Remaining);

        _time.Advance(OneTick);

        Assert.False(_timer.IsRunning);
        Assert.True(_timer.IsCompleted);
        Assert.Equal(TimeSpan.Zero, _timer.Remaining);
    }

    [Fact]
    public void AfterCompletion_ValuesStayFixedAndStartDoesNothing()
    {
        _timer.Start();
        _time.Advance(Duration * 3);
        _timer.Pause();
        _timer.Start();
        _time.Advance(Duration);

        Assert.True(_timer.IsCompleted);
        Assert.False(_timer.IsRunning);
        Assert.Equal(Duration, _timer.Elapsed);
        Assert.Equal(TimeSpan.Zero, _timer.Remaining);
    }

    [Fact]
    public void Pause_KeepsRemainingUntilResumed()
    {
        _timer.Start();
        _time.Advance(TimeSpan.FromMinutes(4));
        _timer.Pause();
        _time.Advance(TimeSpan.FromHours(1));
        Assert.True(_timer.HasStarted);
        Assert.False(_timer.IsRunning);
        Assert.Equal(TimeSpan.FromMinutes(6), _timer.Remaining);

        _timer.Start();
        _time.Advance(TimeSpan.FromMinutes(6));

        Assert.True(_timer.IsCompleted);
    }

    [Fact]
    public void Reset_AfterCompletion_AllowsNewDurationAndRestart()
    {
        _timer.Start();
        _time.Advance(Duration);
        _timer.Reset();
        _timer.Duration = TimeSpan.FromSeconds(30);
        _timer.Start();
        _time.Advance(TimeSpan.FromSeconds(10));

        Assert.True(_timer.IsRunning);
        Assert.Equal(TimeSpan.FromSeconds(20), _timer.Remaining);
    }

    [Fact]
    public void Duration_CannotChangeUntilReset()
    {
        _timer.Start();
        Assert.Throws<InvalidOperationException>(() => _timer.Duration = TimeSpan.FromMinutes(1));

        _time.Advance(TimeSpan.FromSeconds(1));
        _timer.Pause();
        Assert.Throws<InvalidOperationException>(() => _timer.Duration = TimeSpan.FromMinutes(1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Duration_MustBePositive(int seconds) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => _timer.Duration = TimeSpan.FromSeconds(seconds));
}
