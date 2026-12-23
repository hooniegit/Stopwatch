namespace StopwatchApp.Core;

/// <summary>
/// 정해진 길이를 세는 카운트다운. 완료 여부도 읽는 시점의 경과 시간으로 판단하므로 별도의 완료 처리가 필요 없다.
/// </summary>
public sealed class CountdownTimer
{
    private readonly ElapsedClock _clock;
    private TimeSpan _duration;

    public CountdownTimer(TimeProvider timeProvider, TimeSpan duration)
    {
        _clock = new ElapsedClock(timeProvider);
        Duration = duration;
    }

    /// <summary>타이머 길이. 시작한 뒤에는 초기화하기 전까지 바꿀 수 없다.</summary>
    public TimeSpan Duration
    {
        get => _duration;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero);
            if (HasStarted) throw new InvalidOperationException("진행 중인 타이머의 길이는 바꿀 수 없습니다.");
            _duration = value;
        }
    }

    /// <summary>시작한 적이 있고 아직 초기화하지 않았는지 여부. 일시정지와 완료 상태도 포함한다.</summary>
    public bool HasStarted => _clock.IsRunning || _clock.Elapsed > TimeSpan.Zero;

    public bool IsRunning => _clock.IsRunning && !IsCompleted;

    public bool IsCompleted => _clock.Elapsed >= _duration;

    /// <summary>경과 시간. 완료된 뒤에는 <see cref="Duration"/>에서 멈춘다.</summary>
    public TimeSpan Elapsed
    {
        get
        {
            var elapsed = _clock.Elapsed;
            return elapsed < _duration ? elapsed : _duration;
        }
    }

    public TimeSpan Remaining => _duration - Elapsed;

    /// <summary>시작하거나 재개한다. 완료된 타이머는 초기화해야 다시 시작할 수 있다.</summary>
    public void Start()
    {
        if (!IsCompleted) _clock.Start();
    }

    public void Pause() => _clock.Pause();

    public void Reset() => _clock.Reset();
}
