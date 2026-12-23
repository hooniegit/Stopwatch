namespace StopwatchApp.Core;

/// <summary>시간 길이를 화면과 알림에 표시할 문자열로 바꾼다. 24시간을 넘으면 시간 자리가 계속 늘어난다.</summary>
public static class TimeText
{
    /// <summary>1/100초까지 표시한다(버림).</summary>
    public static string Hundredths(TimeSpan time) => $"{Seconds(time)}.{time.Milliseconds / 10:00}";

    /// <summary>초까지 표시한다(버림).</summary>
    public static string Seconds(TimeSpan time) =>
        $"{(long)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}";

    /// <summary>초까지 표시한다(올림). 잔여 시간이 실제로 0이 될 때 00:00:00이 되도록 한다.</summary>
    public static string SecondsRoundedUp(TimeSpan time) =>
        Seconds(TimeSpan.FromSeconds((time.Ticks + TimeSpan.TicksPerSecond - 1) / TimeSpan.TicksPerSecond));
}
