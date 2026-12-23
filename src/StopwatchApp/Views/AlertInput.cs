using StopwatchApp.Core;

namespace StopwatchApp.Views;

/// <summary>알림 설정 입력을 검증한다. 오류가 있으면 화면에 보여 줄 메시지를, 없으면 null을 돌려준다.</summary>
public static class AlertInput
{
    public static string? ReadInterval(string text, out int seconds)
    {
        seconds = 0;
        if (!TimeInput.TryParse(text, out var interval)) return "주기를 분:초 또는 시:분:초로 입력하세요";
        if (interval < AlertSchedule.MinInterval || interval > AlertSchedule.MaxInterval)
            return "주기는 10초 이상 24시간 이하로 입력하세요";
        seconds = (int)interval.TotalSeconds;
        return null;
    }

    public static string? ReadPoints(string text, out int[] seconds)
    {
        seconds = [];
        if (!TimeInput.TryParseList(text, out var points, out var invalid))
            return $"'{invalid}'을(를) 분:초 또는 시:분:초로 입력하세요";

        var values = points.Select(point => (int)point.TotalSeconds).Where(value => value > 0).Distinct().Order().ToArray();
        if (values.Length == 0) return "알릴 시간을 하나 이상 입력하세요";
        if (values.Length > AlertSchedule.MaxPoints) return $"지정 시간은 최대 {AlertSchedule.MaxPoints}개까지 입력할 수 있습니다";
        seconds = values;
        return null;
    }
}
