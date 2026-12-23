namespace StopwatchApp.Core;

/// <summary>알림의 제목과 본문을 만든다.</summary>
public static class AlertText
{
    // NotifyIcon이 허용하는 본문 길이
    private const int MaxBodyLength = 255;

    /// <summary>동시에 도달한 알림을 한 건으로 합친다.</summary>
    /// <param name="alerts">한 건 이상의 알림.</param>
    /// <param name="zone">Realtime 알림을 표시할 시간대.</param>
    public static (string Title, string Body) Compose(IReadOnlyList<Alert> alerts, TimeZoneInfo zone)
    {
        if (alerts.Count == 1) return (Title(alerts[0].Source), Body(alerts[0], zone));

        var title = string.Join(" · ", alerts.Select(alert => Title(alert.Source)));
        var body = string.Join('\n', alerts.Select(alert => $"{Title(alert.Source)}: {Body(alert, zone)}"));
        return (title, body.Length <= MaxBodyLength ? body : body[..MaxBodyLength]);
    }

    private static string Title(AlertSource source) => source switch
    {
        AlertSource.TimerCompleted => "Timer 완료",
        _ => source.ToString(),
    };

    private static string Body(Alert alert, TimeZoneInfo zone) => alert.Source switch
    {
        AlertSource.Realtime =>
            $"{TimeZoneInfo.ConvertTime(alert.Instant, zone):HH\\:mm\\:ss} {TimeZones.Label(zone, alert.Instant)}",
        AlertSource.Stopwatch => $"경과 {TimeText.Seconds(alert.Point)}",
        AlertSource.Timer => $"경과 {TimeText.Seconds(alert.Point)} · 잔여 {TimeText.Seconds(alert.Remaining)}",
        _ => $"{TimeText.Seconds(alert.Point)} 타이머가 끝났습니다",
    };
}
