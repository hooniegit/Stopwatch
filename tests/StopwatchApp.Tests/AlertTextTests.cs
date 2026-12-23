using StopwatchApp.Core;

namespace StopwatchApp.Tests;

public class AlertTextTests
{
    private static readonly TimeZoneInfo Seoul = TimeZones.Resolve("Korea Standard Time");
    private static readonly Alert Realtime = new(
        AlertSource.Realtime, TimeSpan.FromHours(1), new DateTimeOffset(2026, 12, 23, 5, 30, 0, TimeSpan.Zero));
    private static readonly Alert Completed = new(AlertSource.TimerCompleted, TimeSpan.FromMinutes(10));

    [Fact]
    public void Single_UsesFeatureNameAsTitle()
    {
        var (title, body) = AlertText.Compose([Realtime], Seoul);
        Assert.Equal("Realtime", title);
        Assert.StartsWith("14:30:00 (UTC+09:00) ", body);

        Assert.Equal(("Stopwatch", "경과 00:10:00"),
            AlertText.Compose([new Alert(AlertSource.Stopwatch, TimeSpan.FromMinutes(10))], Seoul));
        Assert.Equal(("Timer", "경과 00:09:00 · 잔여 00:01:00"),
            AlertText.Compose([new Alert(AlertSource.Timer, TimeSpan.FromMinutes(9), Remaining: TimeSpan.FromMinutes(1))], Seoul));
        Assert.Equal(("Timer 완료", "00:10:00 타이머가 끝났습니다"), AlertText.Compose([Completed], Seoul));
    }

    [Fact]
    public void Multiple_AreMergedIntoOneNotification()
    {
        var (title, body) = AlertText.Compose([Realtime, Completed], Seoul);

        Assert.Equal("Realtime · Timer 완료", title);
        Assert.Equal(2, body.Split('\n').Length);
        Assert.EndsWith("Timer 완료: 00:10:00 타이머가 끝났습니다", body);
    }

    [Fact]
    public void AllSources_FitNotifyIconLimitsInEveryZone()
    {
        var stopwatch = new Alert(AlertSource.Stopwatch, TimeSpan.FromHours(1000));
        foreach (var zone in TimeZoneInfo.GetSystemTimeZones())
        {
            var (title, body) = AlertText.Compose([Realtime, stopwatch, Completed], zone);

            Assert.InRange(title.Length, 1, 63);
            Assert.InRange(body.Length, 1, 255);
            Assert.EndsWith("끝났습니다", body);
        }
    }
}
