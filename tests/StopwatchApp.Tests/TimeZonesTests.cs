using StopwatchApp.Core;

namespace StopwatchApp.Tests;

public class TimeZonesTests
{
    private static readonly TimeZoneInfo NewYork = TimeZones.Resolve("Eastern Standard Time");
    private static readonly TimeZoneInfo Seoul = TimeZones.Resolve("Korea Standard Time");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("No Such Zone")]
    public void Resolve_MissingOrUnknownId_FallsBackToSystem(string? id) =>
        Assert.Equal(TimeZoneInfo.Local.Id, TimeZones.Resolve(id).Id);

    // 2026년 미국 서머타임: 3월 8일 07:00 UTC 시작, 11월 1일 06:00 UTC 종료
    [Theory]
    [InlineData("2026-03-08T06:59:59Z", "(UTC-05:00) ", 1)]
    [InlineData("2026-03-08T07:00:00Z", "(UTC-04:00) ", 3)]
    [InlineData("2026-11-01T05:59:59Z", "(UTC-04:00) ", 1)]
    [InlineData("2026-11-01T06:00:00Z", "(UTC-05:00) ", 1)]
    public void DaylightSaving_ChangesOffsetAndLocalHour(string utc, string expectedPrefix, int expectedHour)
    {
        var instant = DateTimeOffset.Parse(utc, System.Globalization.CultureInfo.InvariantCulture);

        Assert.StartsWith(expectedPrefix, TimeZones.Label(NewYork, instant));
        Assert.Equal(expectedHour, TimeZoneInfo.ConvertTime(instant, NewYork).Hour);
    }

    [Fact]
    public void TryToInstant_UsesZoneOffsetForLocalTime()
    {
        Assert.True(TimeZones.TryToInstant(new DateTime(2026, 7, 1, 9, 0, 0), NewYork, out var summer));
        Assert.True(TimeZones.TryToInstant(new DateTime(2026, 7, 1, 9, 0, 0), Seoul, out var seoul));

        Assert.Equal(new DateTimeOffset(2026, 7, 1, 13, 0, 0, TimeSpan.Zero), summer);
        Assert.Equal(new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero), seoul);
    }

    [Fact]
    public void TryToInstant_SkippedTimeIsRejected()
    {
        Assert.False(TimeZones.TryToInstant(new DateTime(2026, 3, 8, 2, 30, 0), NewYork, out _));
        Assert.True(TimeZones.TryToInstant(new DateTime(2026, 3, 8, 3, 0, 0), NewYork, out _));
    }

    [Fact]
    public void TryToInstant_RepeatedTimeMeansStandardTime()
    {
        Assert.True(TimeZones.TryToInstant(new DateTime(2026, 11, 1, 1, 30, 0), NewYork, out var instant));

        Assert.Equal(new DateTimeOffset(2026, 11, 1, 6, 30, 0, TimeSpan.Zero), instant);
    }

    [Fact]
    public void Label_ContainsOffsetOnlyOnce()
    {
        foreach (var zone in TimeZoneInfo.GetSystemTimeZones())
        {
            var label = TimeZones.Label(zone, DateTimeOffset.UnixEpoch);

            Assert.Matches(@"^\(UTC[+-]\d\d:\d\d\) \S", label);
            Assert.Equal(0, label.IndexOf("(UTC", StringComparison.Ordinal));
            Assert.Equal(0, label.LastIndexOf("(UTC", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("seoul", true)]
    [InlineData("asia  SEOUL", true)]
    [InlineData("+09:00", true)]
    [InlineData("seoul london", false)]
    public void Matches_FindsByAnyNameIgnoringCase(string query, bool expected) =>
        Assert.Equal(expected, TimeZones.Matches(Seoul, query));

    [Fact]
    public void Matches_FindsCityWrittenWithSpace() => Assert.True(TimeZones.Matches(NewYork, "new york"));
}
