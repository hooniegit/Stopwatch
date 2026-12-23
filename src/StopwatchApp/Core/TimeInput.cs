using System.Globalization;

namespace StopwatchApp.Core;

/// <summary>사용자가 입력한 시간 길이를 읽는다.</summary>
public static class TimeInput
{
    private const int MaxLeadingDigits = 4;

    /// <summary>
    /// "분:초" 또는 "시:분:초"를 읽는다. 맨 앞 자리는 59를 넘어도 되므로 90:00은 1시간 30분이다.
    /// 단위가 모호한 숫자 하나는 받지 않는다.
    /// </summary>
    public static bool TryParse(string text, out TimeSpan time)
    {
        time = default;
        var parts = text.Trim().Split(':');
        if (parts.Length is not (2 or 3) || parts[0].Length > MaxLeadingDigits) return false;

        var seconds = 0L;
        for (var i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out var value)) return false;
            if (i > 0 && value > 59) return false;
            seconds = (seconds * 60) + value;
        }

        time = TimeSpan.FromSeconds(seconds);
        return true;
    }

    /// <summary>쉼표나 줄바꿈으로 구분한 여러 시간을 읽는다. 하나라도 잘못되면 그 값을 돌려준다.</summary>
    public static bool TryParseList(string text, out IReadOnlyList<TimeSpan> times, out string? invalidItem)
    {
        var result = new List<TimeSpan>();
        times = result;
        invalidItem = null;
        foreach (var item in text.Split([',', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!TryParse(item, out var time))
            {
                invalidItem = item;
                return false;
            }

            result.Add(time);
        }

        return true;
    }
}
