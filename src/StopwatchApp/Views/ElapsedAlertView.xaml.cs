using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StopwatchApp.Core;
using StopwatchApp.Services;

namespace StopwatchApp.Views;

/// <summary>Stopwatch와 Timer의 알림 설정 화면. 저장을 눌러야 설정 객체에 반영된다.</summary>
public partial class ElapsedAlertView : UserControl
{
    private ElapsedAlertSettings _settings = new();

    public ElapsedAlertView() => InitializeComponent();

    /// <summary>저장했거나 취소해 화면을 닫아야 할 때 발생한다. 저장했으면 true이다.</summary>
    public event Action<bool>? Closed;

    /// <summary>현재 설정을 채운다. Timer 설정이면 경과/잔여 선택도 표시한다.</summary>
    public void Open(ElapsedAlertSettings settings)
    {
        _settings = settings;
        EnabledBox.IsChecked = settings.Enabled;
        IntervalBox.Text = TimeText.Seconds(TimeSpan.FromSeconds(settings.IntervalSeconds));
        PointsBox.Text = string.Join(", ", settings.PointsSeconds.Select(point => TimeText.Seconds(TimeSpan.FromSeconds(point))));
        IntervalChoice.IsChecked = settings.Mode == AlertMode.Interval;
        PointsChoice.IsChecked = settings.Mode == AlertMode.Points;

        var timerSettings = settings as TimerAlertSettings;
        BasisPanel.Visibility = timerSettings is null ? Visibility.Collapsed : Visibility.Visible;
        RemainingChoice.IsChecked = timerSettings?.PointBasis == PointBasis.Remaining;
        ElapsedChoice.IsChecked = timerSettings?.PointBasis == PointBasis.Elapsed;

        ErrorText.Text = null;
        UpdateLayout();
        EnabledBox.Focus();
    }

    private void Save()
    {
        var enabled = EnabledBox.IsChecked == true;
        var mode = PointsChoice.IsChecked == true ? AlertMode.Points : AlertMode.Interval;
        var intervalError = AlertInput.ReadInterval(IntervalBox.Text, out var intervalSeconds);
        var pointsError = AlertInput.ReadPoints(PointsBox.Text, out var pointsSeconds);

        // 쓰지 않는 값의 오류로 저장을 막지 않는다. 그 값은 이전 설정을 그대로 둔다.
        var error = !enabled ? null : mode == AlertMode.Interval ? intervalError : pointsError;
        if (error is not null)
        {
            ErrorText.Text = error;
            return;
        }

        _settings.Enabled = enabled;
        _settings.Mode = mode;
        if (intervalError is null) _settings.IntervalSeconds = intervalSeconds;
        if (pointsError is null) _settings.PointsSeconds = pointsSeconds;
        if (_settings is TimerAlertSettings timerSettings)
            timerSettings.PointBasis = ElapsedChoice.IsChecked == true ? PointBasis.Elapsed : PointBasis.Remaining;
        Closed?.Invoke(true);
    }

    private void OnModeChanged(object sender, RoutedEventArgs e)
    {
        var usesPoints = PointsChoice.IsChecked == true;
        IntervalPanel.Visibility = usesPoints ? Visibility.Collapsed : Visibility.Visible;
        PointsPanel.Visibility = usesPoints ? Visibility.Visible : Visibility.Collapsed;
        ErrorText.Text = null;
    }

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
