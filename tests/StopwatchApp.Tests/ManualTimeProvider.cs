namespace StopwatchApp.Tests;

/// <summary>테스트가 직접 진행시키는 시계.</summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    // 0이 아닌 값에서 시작해, 시작 타임스탬프를 빠뜨리면 드러나게 한다.
    private long _timestamp = 123_456_789;

    /// <summary>시스템 시각. 직접 바꾸면 사용자가 시계를 변경한 상황이 된다.</summary>
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 23, 0, 0, 0, TimeSpan.Zero);

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => _timestamp;

    public override DateTimeOffset GetUtcNow() => UtcNow;

    /// <summary>단조 시계와 시스템 시각을 함께 진행시킨다.</summary>
    public void Advance(TimeSpan time)
    {
        _timestamp += time.Ticks;
        UtcNow += time;
    }
}
