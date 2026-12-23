namespace StopwatchApp.Core;

/// <summary>
/// 원점부터 흐른 시간을 기준으로 알림 시점을 계산하는 불변 객체.
/// 원점은 Realtime이면 기준 시각, Stopwatch와 Timer이면 경과 0이다.
/// </summary>
public sealed class AlertSchedule
{
    public const int MaxPoints = 20;

    public static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan MaxInterval = TimeSpan.FromHours(24);

    // 주기 방식이면 _interval, 지정 시간 방식이면 _points(오름차순, 중복 없음)를 쓴다.
    private readonly TimeSpan _interval;
    private readonly TimeSpan[]? _points;

    // 이 시점부터는 알리지 않는다. Timer에서는 완료 시점이며, 완료 알림이 대신한다.
    private readonly TimeSpan _end;

    private AlertSchedule(TimeSpan interval, TimeSpan[]? points, TimeSpan end)
    {
        _interval = interval;
        _points = points;
        _end = end;
    }

    /// <summary>원점과 그 이후 <paramref name="interval"/>의 배수마다 알린다.</summary>
    /// <param name="end">지정하면 이 시점 전까지만 알린다.</param>
    public static AlertSchedule Every(TimeSpan interval, TimeSpan? end = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(interval, MinInterval);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(interval, MaxInterval);
        return new AlertSchedule(interval, null, end ?? TimeSpan.MaxValue);
    }

    /// <summary>지정한 경과 시간마다 한 번씩 알린다. 0 이하이거나 <paramref name="end"/> 이후인 값은 무시한다.</summary>
    public static AlertSchedule At(IEnumerable<TimeSpan> points, TimeSpan? end = null)
    {
        var limit = end ?? TimeSpan.MaxValue;
        var distinct = points.Distinct().ToArray();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(distinct.Length, MaxPoints, nameof(points));
        return new AlertSchedule(
            TimeSpan.Zero, distinct.Where(point => point > TimeSpan.Zero && point < limit).Order().ToArray(), limit);
    }

    /// <summary>길이가 <paramref name="duration"/>인 타이머에서 잔여 시간이 지정한 값이 될 때마다 알린다.</summary>
    public static AlertSchedule AtRemaining(IEnumerable<TimeSpan> remainingPoints, TimeSpan duration) =>
        At(remainingPoints.Select(remaining => duration - remaining), duration);

    /// <summary><paramref name="elapsed"/>보다 뒤에 오는 첫 알림 시점. 더 없으면 null.</summary>
    /// <param name="elapsed">원점부터 흐른 시간. 원점이 미래이면 음수이다.</param>
    public TimeSpan? NextAfter(TimeSpan elapsed)
    {
        if (_points is not null)
        {
            foreach (var point in _points)
            {
                if (point > elapsed) return point;
            }

            return null;
        }

        var next = elapsed < TimeSpan.Zero ? TimeSpan.Zero : LastMultipleUpTo(elapsed) + _interval;
        return next < _end ? next : null;
    }

    /// <summary>
    /// <paramref name="after"/>보다 뒤이고 <paramref name="upTo"/>까지 도달한 알림 시점 중 가장 최신 것. 없으면 null.
    /// 여러 시점을 놓쳤어도 하나만 돌려주므로 밀린 알림이 연속으로 나가지 않는다.
    /// </summary>
    public TimeSpan? LatestBetween(TimeSpan after, TimeSpan upTo)
    {
        TimeSpan? latest = null;

        if (_points is not null)
        {
            foreach (var point in _points)
            {
                if (point <= upTo) latest = point;
            }
        }
        else if (upTo >= TimeSpan.Zero)
        {
            var last = upTo < _end ? upTo : _end - TimeSpan.FromTicks(1);
            latest = LastMultipleUpTo(last);
        }

        return latest > after ? latest : null;
    }

    // TimeSpan끼리의 나눗셈은 double이라 배수 경계에서 오차가 날 수 있으므로 정수 틱으로 계산한다.
    private TimeSpan LastMultipleUpTo(TimeSpan elapsed) =>
        TimeSpan.FromTicks(elapsed.Ticks - (elapsed.Ticks % _interval.Ticks));
}
