using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StopwatchApp.Core;
using StopwatchApp.Services;

namespace StopwatchApp.Views;

/// <summary>Realtime의 알림 설정 화면. 기준 시각은 화면을 열 때 선택된 시간대로 입력받는다.</summary>
public partial class RealtimeAlertView : UserControl
{
    // 시간대 변환이 DateTime 범위를 벗어나지 않는, 실제로 쓸 만한 연도 범위
    private const int MinYear = 1900;
    private const int MaxYear = 2999;

    private RealtimeAlertSettings _settings = new();
    private TimeZoneInfo _zone = TimeZoneInfo.Utc;

    public RealtimeAlertView() => InitializeComponent();

    /// <summary>저장했거나 취소해 화면을 닫아야 할 때 발생한다. 저장했으면 true이다.</summary>
    public event Action<bool>? Closed;

    public void Open(RealtimeAlertSettings settings, TimeZoneInfo zone, DateTimeOffset utcNow)
    {
        _settings = settings;
        _zone = zone;

        // 저장된 기준이 없으면 오늘 0시를 제안한다. 매시 정각처럼 흔한 주기에 바로 쓸 수 있다.
        var anchor = settings.AnchorUtc is { } saved
            ? TimeZoneInfo.ConvertTime(saved, zone).DateTime
            : TimeZoneInfo.ConvertTime(utcNow, zone).Date;
        EnabledBox.IsChecked = settings.Enabled;
        DateBox.Text = anchor.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        TimeBox.Text = anchor.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        IntervalBox.Text = TimeText.Seconds(TimeSpan.FromSeconds(settings.IntervalSeconds));
        ZoneHint.Text = TimeZones.Label(zone, utcNow);

        ErrorText.Text = null;
        UpdateLayout();
        EnabledBox.Focus();
    }

    private void Save()
    {
        var enabled = EnabledBox.IsChecked == true;
        var anchorError = ReadAnchor(out var anchor);
        var intervalError = AlertInput.ReadInterval(IntervalBox.Text, out var intervalSeconds);

        // 알림을 끌 때는 입력 오류로 막지 않는다. 잘못된 값은 이전 설정을 그대로 둔다.
        if (enabled && (anchorError ?? intervalError) is { } error)
        {
            ErrorText.Text = error;
            return;
        }

        _settings.Enabled = enabled;
        if (anchorError is null) _settings.AnchorUtc = anchor;
        if (intervalError is null) _settings.IntervalSeconds = intervalSeconds;
        Closed?.Invoke(true);
    }

    private string? ReadAnchor(out DateTimeOffset anchor)
    {
        anchor = default;
        if (!TryParse(DateBox.Text, ["yyyy-M-d"], out var date) || date.Year is < MinYear or > MaxYear)
            return "날짜를 2026-01-31 형식으로 입력하세요";
        if (!TryParse(TimeBox.Text, ["H:m:s", "H:m"], out var time))
            return "기준 시각을 09:00:00 형식으로 입력하세요";
        return TimeZones.TryToInstant(date.Date + time.TimeOfDay, _zone, out anchor)
            ? null
            : "서머타임 전환으로 존재하지 않는 시각입니다";
    }

    private static bool TryParse(string text, string[] formats, out DateTime value) =>
        DateTime.TryParseExact(text.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out value);

    private void OnTextChanged(object sender, TextChangedEventArgs e) => ErrorText.Text = null;

    private void OnSaveClick(object sender, RoutedEventArgs e) => Save();

    private void OnCancelClick(object sender, RoutedEventArgs e) => Closed?.Invoke(false);

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) Closed?.Invoke(false);
        else if (e.Key == Key.Enter && e.OriginalSource is TextBox) Save();
        else return;
        e.Handled = true;
    }
}
