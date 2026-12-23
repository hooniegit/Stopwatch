using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StopwatchApp.Core;
using StopwatchApp.Services;

namespace StopwatchApp.Views;

/// <summary>카운트다운. 시작 전에는 시간 입력란을, 시작한 뒤에는 잔여 시간을 표시한다.</summary>
public partial class TimerView : UserControl
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(100);

    private readonly DisplayRefresher _refresher;
    private CountdownTimer _timer = new(TimeProvider.System, TimeSpan.FromMinutes(10));
    private TimerAlertSettings _alert = new();

    public TimerView()
    {
        InitializeComponent();
        _refresher = new DisplayRefresher(this, UpdateDisplay);
        AlertPanel.Closed += OnAlertPanelClosed;

        foreach (var box in new[] { HoursBox, MinutesBox, SecondsBox })
        {
            box.PreviewTextInput += (_, e) => e.Handled = !e.Text.All(char.IsAsciiDigit);
            box.GotKeyboardFocus += (_, _) => box.SelectAll();
            box.LostKeyboardFocus += (_, _) =>
            {
                if (TryParse(box, 99, out var value)) box.Text = value.ToString("00", CultureInfo.InvariantCulture);
            };
            box.TextChanged += (_, _) => ShowStatus(null);
        }
    }

    /// <summary>새로운 길이로 시작했을 때 발생한다.</summary>
    public event Action<TimeSpan>? DurationChanged;

    /// <summary>시작, 일시정지, 초기화로 시간의 흐름이 바뀐 직후에 발생한다.</summary>
    public event Action? StateChanged;

    /// <summary>알림 설정을 저장했을 때 발생한다.</summary>
    public event Action? AlertChanged;

    public void Initialize(CountdownTimer timer, TimerAlertSettings alert)
    {
        _timer = timer;
        _alert = alert;
        AlertButton.Tag = alert.Enabled;
        FillInput(timer.Duration);
        _refresher.Refresh();
    }

    private TimeSpan? UpdateDisplay()
    {
        var hasStarted = _timer.HasStarted;
        var isCompleted = _timer.IsCompleted;
        var isRunning = _timer.IsRunning;

        RemainingText.Text = TimeText.SecondsRoundedUp(_timer.Remaining);
        RemainingText.Visibility = hasStarted ? Visibility.Visible : Visibility.Collapsed;
        InputPanel.Visibility = hasStarted ? Visibility.Collapsed : Visibility.Visible;
        ToggleButton.Content = isRunning ? "일시정지" : hasStarted && !isCompleted ? "계속" : "시작";
        ToggleButton.IsEnabled = !isCompleted;
        ResetButton.IsEnabled = hasStarted;
        if (hasStarted) ShowStatus(isCompleted ? "완료" : null);

        return isRunning ? RefreshInterval : null;
    }

    private void OnToggleClick(object sender, RoutedEventArgs e) => Toggle();

    private void OnInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        Toggle();
        e.Handled = true;
    }

    private void Toggle()
    {
        if (_timer.IsRunning)
        {
            _timer.Pause();
        }
        else
        {
            if (!_timer.HasStarted && !ApplyInput()) return;
            _timer.Start();
        }

        StateChanged?.Invoke();
        _refresher.Refresh();
        ToggleButton.Focus();
    }

    private void OnResetClick(object sender, RoutedEventArgs e)
    {
        _timer.Reset();
        FillInput(_timer.Duration);
        ShowStatus(null);
        StateChanged?.Invoke();
        _refresher.Refresh();

        // 초기화 버튼이 비활성화되면서 잃는 키보드 포커스를 시작 버튼으로 옮긴다.
        ToggleButton.Focus();
    }

    private void OnAlertClick(object sender, RoutedEventArgs e)
    {
        MainPanel.Visibility = Visibility.Collapsed;
        AlertPanel.Visibility = Visibility.Visible;
        AlertPanel.Open(_alert);
    }

    private void OnAlertPanelClosed(bool saved)
    {
        AlertPanel.Visibility = Visibility.Collapsed;
        MainPanel.Visibility = Visibility.Visible;
        AlertButton.Tag = _alert.Enabled;
        MainPanel.UpdateLayout();
        AlertButton.Focus();
        if (saved) AlertChanged?.Invoke();
    }

    private bool ApplyInput()
    {
        if (!TryParse(HoursBox, 99, out var hours)
            || !TryParse(MinutesBox, 59, out var minutes)
            || !TryParse(SecondsBox, 59, out var seconds))
        {
            ShowStatus("시간은 0~99, 분과 초는 0~59로 입력하세요", isError: true);
            return false;
        }

        var duration = new TimeSpan(hours, minutes, seconds);
        if (duration == TimeSpan.Zero)
        {
            ShowStatus("1초 이상으로 입력하세요", isError: true);
            return false;
        }

        if (duration != _timer.Duration)
        {
            _timer.Duration = duration;
            DurationChanged?.Invoke(duration);
        }

        return true;
    }

    /// <summary>빈 칸은 0으로 읽는다. 붙여넣기로 숫자가 아닌 값이 들어올 수 있어 여기서 다시 검사한다.</summary>
    private static bool TryParse(TextBox box, int max, out int value)
    {
        value = 0;
        return box.Text.Length == 0
            || (int.TryParse(box.Text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value <= max);
    }

    private void FillInput(TimeSpan duration)
    {
        HoursBox.Text = ((int)duration.TotalHours).ToString("00", CultureInfo.InvariantCulture);
        MinutesBox.Text = duration.Minutes.ToString("00", CultureInfo.InvariantCulture);
        SecondsBox.Text = duration.Seconds.ToString("00", CultureInfo.InvariantCulture);
    }

    private void ShowStatus(string? message, bool isError = false)
    {
        StatusText.Text = message;
        StatusText.SetResourceReference(TextBlock.ForegroundProperty, isError ? "Brush.Error" : "Brush.Accent");
    }
}
