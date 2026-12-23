using StopwatchApp.Core;

namespace StopwatchApp.Tests;

public class AlertScheduleTests
{
    private static readonly TimeSpan OneTick = TimeSpan.FromTicks(1);

    [Fact]
    public void Every_AroundMultiple_MovesToNextOnlyWhenReached()
    {
        var schedule = AlertSchedule.Every(Minutes(25));

        Assert.Equal(Minutes(50), schedule.NextAfter(Minutes(50) - OneTick));
        Assert.Equal(Minutes(75), schedule.NextAfter(Minutes(50)));
        Assert.Equal(Minutes(75), schedule.NextAfter(Minutes(50) + OneTick));
    }

    [Fact]
    public void Every_RequirementExampleR3_NineFortyGoesToNineFifty()
    {
        var anchor = new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.FromHours(9));
        var now = anchor.AddMinutes(40);

        var next = AlertSchedule.Every(Minutes(25)).NextAfter(now - anchor);

        Assert.Equal(anchor.AddMinutes(50), anchor + next);
    }

    [Fact]
    public void Every_FutureOrigin_StartsAtOriginItself()
    {
        var schedule = AlertSchedule.Every(Minutes(25));

        Assert.Equal(TimeSpan.Zero, schedule.NextAfter(-Minutes(90)));
        Assert.Null(schedule.LatestBetween(-Minutes(90), -OneTick));
        Assert.Equal(TimeSpan.Zero, schedule.LatestBetween(-OneTick, TimeSpan.Zero));
    }

    [Fact]
    public void Every_StartingFromZero_DoesNotAlertAtZero()
    {
        var schedule = AlertSchedule.Every(Minutes(1));

        Assert.Equal(Minutes(1), schedule.NextAfter(TimeSpan.Zero));
        Assert.Null(schedule.LatestBetween(TimeSpan.Zero, Minutes(1) - OneTick));
    }

    [Fact]
    public void Every_OldOrigin_StaysExactAtTickPrecision()
    {
        // 100년 전 기준 시각. double로 계산하면 1틱을 구분하지 못하는 크기이다.
        var interval = TimeSpan.FromSeconds(10);
        var multiple = interval * 315_576_000;
        var schedule = AlertSchedule.Every(interval);

        Assert.Equal(multiple, schedule.NextAfter(multiple - OneTick));
        Assert.Equal(multiple + interval, schedule.NextAfter(multiple));
        Assert.Equal(multiple - interval, schedule.LatestBetween(TimeSpan.Zero, multiple - OneTick));
    }

    [Fact]
    public void Every_WithEnd_LeavesCompletionToTimer()
    {
        var schedule = AlertSchedule.Every(Minutes(5), end: Minutes(10));

        Assert.Equal(Minutes(5), schedule.NextAfter(TimeSpan.Zero));
        Assert.Null(schedule.NextAfter(Minutes(5)));
        Assert.Equal(Minutes(5), schedule.LatestBetween(TimeSpan.Zero, Minutes(10)));
        Assert.Null(schedule.LatestBetween(Minutes(5), Minutes(10)));
    }

    [Fact]
    public void Every_IntervalLongerThanTimer_NeverAlerts()
    {
        var schedule = AlertSchedule.Every(Minutes(30), end: Minutes(10));

        Assert.Null(schedule.NextAfter(TimeSpan.Zero));
        Assert.Null(schedule.LatestBetween(TimeSpan.Zero, Minutes(10)));
    }

    [Theory]
    [InlineData(9.999, false)]
    [InlineData(10, true)]
    [InlineData(86_400, true)]
    [InlineData(86_400.001, false)]
    public void Every_AcceptsOnlyAllowedInterval(double seconds, bool allowed)
    {
        var error = Record.Exception(() => AlertSchedule.Every(TimeSpan.FromSeconds(seconds)));

        if (allowed) Assert.Null(error);
        else Assert.IsType<ArgumentOutOfRangeException>(error);
    }

    [Fact]
    public void At_SortsAndMergesDuplicatesAndIgnoresInvalidPoints()
    {
        var schedule = AlertSchedule.At(
            [Minutes(7), Minutes(3), Minutes(7), TimeSpan.Zero, -Minutes(1), Minutes(10), Minutes(11)], end: Minutes(10));

        Assert.Equal([Minutes(3), Minutes(7)], Enumerate(schedule));
    }

    [Fact]
    public void At_Empty_NeverAlerts()
    {
        var schedule = AlertSchedule.At([]);

        Assert.Null(schedule.NextAfter(TimeSpan.Zero));
        Assert.Null(schedule.LatestBetween(TimeSpan.Zero, TimeSpan.FromDays(1)));
    }

    [Fact]
    public void At_CountsLimitAfterMergingDuplicates()
    {
        var points = Enumerable.Range(1, AlertSchedule.MaxPoints).Select(i => Minutes(i)).ToArray();

        Assert.Equal(AlertSchedule.MaxPoints, Enumerate(AlertSchedule.At([.. points, .. points])).Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => AlertSchedule.At([.. points, Minutes(100)]));
    }

    [Fact]
    public void AtRemaining_RequirementExampleT2_AlertsAtFiveAndNineMinutes()
    {
        var schedule = AlertSchedule.AtRemaining([Minutes(5), Minutes(1)], Minutes(10));

        Assert.Equal([Minutes(5), Minutes(9)], Enumerate(schedule));
    }

    [Fact]
    public void AtRemaining_StartAndCompletionAndLongerPoints_AreIgnored()
    {
        var schedule = AlertSchedule.AtRemaining([Minutes(10), TimeSpan.Zero, Minutes(12)], Minutes(10));

        Assert.Empty(Enumerate(schedule));
    }

    [Fact]
    public void LatestBetween_AfterLongGap_ReturnsOnlyMostRecent()
    {
        Assert.Equal(Minutes(50), AlertSchedule.Every(Minutes(10)).LatestBetween(Minutes(5), Minutes(59)));
        Assert.Equal(Minutes(9), AlertSchedule.At([Minutes(3), Minutes(9), Minutes(70)]).LatestBetween(Minutes(1), Minutes(59)));
    }

    [Fact]
    public void LatestBetween_ExcludesStartAndIncludesEnd()
    {
        foreach (var schedule in new[] { AlertSchedule.Every(Minutes(10)), AlertSchedule.At([Minutes(10)]) })
        {
            Assert.Equal(Minutes(10), schedule.LatestBetween(Minutes(9), Minutes(10)));
            Assert.Null(schedule.LatestBetween(Minutes(10), Minutes(11)));
        }
    }

    [Fact]
    public void LatestBetween_ClockMovedBackwards_ReturnsNull()
    {
        Assert.Null(AlertSchedule.Every(Minutes(10)).LatestBetween(Minutes(35), Minutes(15)));
        Assert.Null(AlertSchedule.At([Minutes(10)]).LatestBetween(Minutes(35), Minutes(15)));
    }

    /// <summary>불규칙한 간격으로 확인해도 모든 시점을 한 번씩, 순서대로 알리는지 전수 계산과 비교한다.</summary>
    [Fact]
    public void PollingAtRandomTimes_MatchesBruteForce()
    {
        var random = new Random(20261223);
        for (var round = 0; round < 200; round++)
        {
            var end = TimeSpan.FromSeconds(random.Next(20, 600));
            var interval = TimeSpan.FromSeconds(random.Next(10, 90));
            var points = Enumerable.Range(0, random.Next(0, 10)).Select(_ => TimeSpan.FromSeconds(random.Next(1, 700))).ToArray();
            var (schedule, expected) = round % 2 == 0
                ? (AlertSchedule.Every(interval, end),
                    Enumerable.Range(1, 60).Select(i => interval * i).Where(t => t < end).ToArray())
                : (AlertSchedule.At(points, end), points.Where(t => t < end).Distinct().Order().ToArray());

            Assert.Equal(expected, Enumerate(schedule));

            var last = TimeSpan.Zero;
            while (last < end + Minutes(1))
            {
                var now = last + TimeSpan.FromMilliseconds(random.Next(1, 120_000));
                var reached = expected.Where(t => t > last && t <= now).Select(t => (TimeSpan?)t).LastOrDefault();
                Assert.Equal(reached, schedule.LatestBetween(last, now));
                last = now;
            }
        }
    }

    private static List<TimeSpan> Enumerate(AlertSchedule schedule)
    {
        var result = new List<TimeSpan>();
        for (var next = schedule.NextAfter(TimeSpan.Zero); next is { } point; next = schedule.NextAfter(point)) result.Add(point);
        return result;
    }

    private static TimeSpan Minutes(double minutes) => TimeSpan.FromMinutes(minutes);
}
