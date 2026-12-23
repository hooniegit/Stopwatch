using StopwatchApp.Core;

namespace StopwatchApp.Services;

public enum AlertMode
{
    /// <summary>주기마다 반복한다.</summary>
    Interval,

    /// <summary>지정한 시간마다 한 번씩 알린다.</summary>
    Points,
}

public enum PointBasis
{
    Elapsed,
    Remaining,
}

/// <summary>기준 시각부터 주기마다 알리는 설정.</summary>
public sealed class RealtimeAlertSettings
{
    public const int DefaultIntervalSeconds = 60 * 60;

    public bool Enabled { get; set; }

    /// <summary>기준 시각. 한 번도 저장하지 않았으면 null이다.</summary>
    public DateTimeOffset? AnchorUtc { get; set; }

    public int IntervalSeconds { get; set; } = DefaultIntervalSeconds;

    public AlertSchedule? ToSchedule() =>
        Enabled && AnchorUtc is not null ? AlertSchedule.Every(TimeSpan.FromSeconds(IntervalSeconds)) : null;

    internal void Normalize() =>
        IntervalSeconds = AlertSettingsRules.NormalizeInterval(IntervalSeconds, DefaultIntervalSeconds);
}

/// <summary>경과 시간을 기준으로 알리는 설정. 스톱워치가 쓴다.</summary>
public class ElapsedAlertSettings
{
    public const int DefaultIntervalSeconds = 10 * 60;

    public bool Enabled { get; set; }

    public AlertMode Mode { get; set; } = AlertMode.Interval;

    public int IntervalSeconds { get; set; } = DefaultIntervalSeconds;

    public int[] PointsSeconds { get; set; } = [];

    protected IEnumerable<TimeSpan> Points => PointsSeconds.Select(seconds => TimeSpan.FromSeconds(seconds));

    public AlertSchedule? ToSchedule()
    {
        if (!Enabled) return null;
        return Mode == AlertMode.Interval
            ? AlertSchedule.Every(TimeSpan.FromSeconds(IntervalSeconds))
            : AlertSchedule.At(Points);
    }

    internal void Normalize()
    {
        IntervalSeconds = AlertSettingsRules.NormalizeInterval(IntervalSeconds, DefaultIntervalSeconds);
        PointsSeconds = AlertSettingsRules.NormalizePoints(PointsSeconds);
    }
}

/// <summary>타이머의 알림 설정. 지정 시간을 잔여 시간으로도 해석할 수 있다.</summary>
public sealed class TimerAlertSettings : ElapsedAlertSettings
{
    public PointBasis PointBasis { get; set; } = PointBasis.Remaining;

    public AlertSchedule? ToSchedule(TimeSpan duration)
    {
        if (!Enabled) return null;
        if (Mode == AlertMode.Interval) return AlertSchedule.Every(TimeSpan.FromSeconds(IntervalSeconds), duration);
        return PointBasis == PointBasis.Remaining
            ? AlertSchedule.AtRemaining(Points, duration)
            : AlertSchedule.At(Points, duration);
    }
}

internal static class AlertSettingsRules
{
    public static int NormalizeInterval(int seconds, int defaultSeconds) =>
        seconds >= AlertSchedule.MinInterval.TotalSeconds && seconds <= AlertSchedule.MaxInterval.TotalSeconds
            ? seconds
            : defaultSeconds;

    public static int[] NormalizePoints(int[]? points)
    {
        var valid = (points ?? []).Where(seconds => seconds > 0).Distinct().Order().ToArray();
        return valid.Length <= AlertSchedule.MaxPoints ? valid : [];
    }
}
