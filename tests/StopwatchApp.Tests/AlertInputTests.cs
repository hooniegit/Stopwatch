using StopwatchApp.Core;
using StopwatchApp.Views;

namespace StopwatchApp.Tests;

public class AlertInputTests
{
    [Theory]
    [InlineData("5:00", 300)]
    [InlineData(" 00:05:00 ", 300)]
    [InlineData("1:30:00", 5400)]
    [InlineData("90:00", 5400)]
    [InlineData("0:09", 9)]
    public void TryParse_ValidTime(string text, int seconds)
    {
        Assert.True(TimeInput.TryParse(text, out var time));
        Assert.Equal(TimeSpan.FromSeconds(seconds), time);
    }

    [Theory]
    [InlineData("")]
    [InlineData("5")]
    [InlineData("5:60")]
    [InlineData("1:60:00")]
    [InlineData("1:2:3:4")]
    [InlineData("-1:00")]
    [InlineData("+1:00")]
    [InlineData("1: 00")]
    [InlineData("a:00")]
    [InlineData(":30")]
    [InlineData("99999:00")]
    public void TryParse_InvalidTime(string text) => Assert.False(TimeInput.TryParse(text, out _));

    [Theory]
    [InlineData("0:09", false)]
    [InlineData("0:10", true)]
    [InlineData("24:00:00", true)]
    [InlineData("24:00:01", false)]
    [InlineData("abc", false)]
    public void ReadInterval_EnforcesRange(string text, bool valid) =>
        Assert.Equal(valid, AlertInput.ReadInterval(text, out _) is null);

    [Fact]
    public void ReadPoints_SortsMergesAndDropsZero()
    {
        Assert.Null(AlertInput.ReadPoints("10:00, 5:00,\n0:00, 00:05:00,", out var seconds));
        Assert.Equal([300, 600], seconds);
    }

    [Fact]
    public void ReadPoints_ReportsProblem()
    {
        Assert.Contains("'7'", AlertInput.ReadPoints("5:00, 7", out _));
        Assert.NotNull(AlertInput.ReadPoints(" , ", out _));
        Assert.NotNull(AlertInput.ReadPoints("0:00", out _));

        string List(int count) => string.Join(",", Enumerable.Range(1, count).Select(i => $"{i}:00"));
        Assert.Null(AlertInput.ReadPoints(List(AlertSchedule.MaxPoints), out _));
        Assert.NotNull(AlertInput.ReadPoints(List(AlertSchedule.MaxPoints + 1), out _));
    }
}
