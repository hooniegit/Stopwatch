namespace StopwatchApp.Core;

/// <summary>
/// 시작, 일시정지, 재개할 수 있는 경과 시간.
/// 틱을 누적하지 않고 읽을 때마다 단조 시계와의 차이로 계산하므로, 화면 갱신이 멈춰도 오차가 생기지 않는다.
/// </summary>
public sealed class ElapsedClock(TimeProvider timeProvider)
{
    private TimeSpan _accumulated;
    private long _startTimestamp;

    public bool IsRunning { get; private set; }

    public TimeSpan Elapsed => IsRunning
        ? _accumulated + timeProvider.GetElapsedTime(_startTimestamp)
        : _accumulated;

    /// <summary>시작하거나 재개한다. 이미 실행 중이면 아무 일도 하지 않는다.</summary>
    public void Start()
    {
        if (IsRunning) return;
        _startTimestamp = timeProvider.GetTimestamp();
        IsRunning = true;
    }

    public void Pause()
    {
        _accumulated = Elapsed;
        IsRunning = false;
    }

    public void Reset()
    {
        _accumulated = TimeSpan.Zero;
        IsRunning = false;
    }
}
