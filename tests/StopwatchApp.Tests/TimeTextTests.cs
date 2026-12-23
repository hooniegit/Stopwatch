using StopwatchApp.Core;

namespace StopwatchApp.Tests;

public class TimeTextTests
{
    [Theory]
    [InlineData(0, "00:00:00.00", "00:00:00", "00:00:00")]
    [InlineData(1, "00:00:00.00", "00:00:00", "00:00:01")]
    [InlineData(9_999_999, "00:00:00.99", "00:00:00", "00:00:01")]
    [InlineData(10_000_000, "00:00:01.00", "00:00:01", "00:00:01")]
    [InlineData(5_999_900_000, "00:09:59.99", "00:09:59", "00:10:00")]
    public void Formats_RoundAsDocumented(long ticks, string hundredths, string seconds, string roundedUp)
    {
        var time = TimeSpan.FromTicks(ticks);

        Assert.Equal(hundredths, TimeText.Hundredths(time));
        Assert.Equal(seconds, TimeText.Seconds(time));
        Assert.Equal(roundedUp, TimeText.SecondsRoundedUp(time));
    }

    [Fact]
    public void Hours_KeepGrowingPastOneDay()
    {
        var time = new TimeSpan(5, 3, 4, 5);

        Assert.Equal("123:04:05", TimeText.Seconds(time));
        Assert.Equal("100:00:00", TimeText.SecondsRoundedUp(TimeSpan.FromHours(100) - TimeSpan.FromTicks(1)));
    }
}
