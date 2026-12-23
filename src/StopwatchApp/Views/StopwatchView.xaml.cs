using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using StopwatchApp.Core;
using StopwatchApp.Services;

namespace StopwatchApp.Views;

/// <summary>스톱워치 조작과 랩 목록.</summary>
public partial class StopwatchView : UserControl
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(33);

    private readonly DisplayRefresher _refresher;
    private readonly ObservableCollection<LapItem> _laps = [];
    private ElapsedClock _clock = new(TimeProvider.System);
    private ElapsedAlertSettings _alert = new();
    private TimeSpan _lastLapTotal;

    public StopwatchView()
    {
        InitializeComponent();
        LapList.ItemsSource = _laps;
        _refresher = new DisplayRefresher(this, UpdateDisplay);
        AlertPanel.Closed += OnAlertPanelClosed;
    }

    /// <summary>시작, 일시정지, 초기화로 시간의 흐름이 바뀐 직후에 발생한다.</summary>
    public event Action? StateChanged;

    /// <summary>알림 설정을 저장했을 때 발생한다.</summary>
    public event Action? AlertChanged;

    public void Initialize(ElapsedClock clock, ElapsedAlertSettings alert)
    {
        _clock = clock;
        _alert = alert;
        AlertButton.Tag = alert.Enabled;
        _refresher.Refresh();
    }

    private TimeSpan? UpdateDisplay()
    {
        var elapsed = _clock.Elapsed;
        var hasStarted = _clock.IsRunning || elapsed > TimeSpan.Zero;

        ElapsedText.Text = TimeText.Hundredths(elapsed);
        ToggleButton.Content = _clock.IsRunning ? "일시정지" : hasStarted ? "계속" : "시작";
        LapButton.IsEnabled = _clock.IsRunning;
        ResetButton.IsEnabled = hasStarted;

        return _clock.IsRunning ? RefreshInterval : null;
    }

    private void OnToggleClick(object sender, RoutedEventArgs e)
    {
        if (_clock.IsRunning) _clock.Pause();
        else _clock.Start();
        StateChanged?.Invoke();
        _refresher.Refresh();
    }

    private void OnLapClick(object sender, RoutedEventArgs e)
    {
        var total = _clock.Elapsed;
        _laps.Insert(0, new LapItem(_laps.Count + 1, TimeText.Hundredths(total - _lastLapTotal), TimeText.Hundredths(total)));
        _lastLapTotal = total;
        LapRow.Height = new GridLength(2, GridUnitType.Star);
        LapList.ScrollIntoView(_laps[0]);
    }

    private void OnResetClick(object sender, RoutedEventArgs e)
    {
        _clock.Reset();
        _laps.Clear();
        _lastLapTotal = TimeSpan.Zero;
        LapRow.Height = new GridLength(0);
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

    private sealed record LapItem(int Number, string Split, string Total);
}
