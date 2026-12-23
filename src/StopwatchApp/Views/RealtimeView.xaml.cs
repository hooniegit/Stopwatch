using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StopwatchApp.Core;
using StopwatchApp.Services;

namespace StopwatchApp.Views;

/// <summary>선택한 시간대의 현재 시각. 시간대 선택은 같은 자리에서 목록으로 전환해 처리한다.</summary>
public partial class RealtimeView : UserControl
{
    private static readonly CultureInfo Korean = CultureInfo.GetCultureInfo("ko-KR");

    private readonly DisplayRefresher _refresher;
    private TimeProvider _timeProvider = TimeProvider.System;
    private RealtimeAlertSettings _alert = new();
    private string? _zoneId;
    private ZoneItem[] _zones = [];

    public RealtimeView()
    {
        InitializeComponent();
        _refresher = new DisplayRefresher(this, UpdateClock);
        AlertPanel.Closed += OnAlertPanelClosed;
    }

    /// <summary>시간대가 바뀌었을 때 새 ID로 발생한다. null은 시스템 시간대이다.</summary>
    public event Action<string?>? TimeZoneChanged;

    /// <summary>알림 설정을 저장했을 때 발생한다.</summary>
    public event Action? AlertChanged;

    public void Initialize(TimeProvider timeProvider, string? timeZoneId, RealtimeAlertSettings alert)
    {
        _alert = alert;
        AlertButton.Tag = alert.Enabled;
        _timeProvider = timeProvider;
        _zoneId = timeZoneId;
        Refresh();
    }

    /// <summary>시스템 시각이나 시간대가 바뀌었을 때 즉시 다시 표시한다.</summary>
    public void Refresh() => _refresher.Refresh();

    private TimeSpan? UpdateClock()
    {
        var utcNow = _timeProvider.GetUtcNow();
        var zone = TimeZones.Resolve(_zoneId);
        var now = TimeZoneInfo.ConvertTime(utcNow, zone);

        ClockText.Text = now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        DateText.Text = now.ToString("yyyy-MM-dd (ddd)", Korean);
        ZoneText.Text = TimeZones.Label(zone, utcNow);

        // 다음 초 경계 직후에 갱신한다. 경계보다 일찍 깨어나 같은 초를 다시 그리지 않도록 조금 여유를 둔다.
        return TimeSpan.FromMilliseconds(1005 - utcNow.Millisecond);
    }

    private void OnZoneButtonClick(object sender, RoutedEventArgs e)
    {
        var utcNow = _timeProvider.GetUtcNow();
        _zones =
        [
            new ZoneItem(null, $"시스템 시간대 · {TimeZones.Label(TimeZoneInfo.Local, utcNow)}", TimeZoneInfo.Local),
            .. TimeZoneInfo.GetSystemTimeZones().Select(zone => new ZoneItem(zone.Id, TimeZones.Label(zone, utcNow), zone)),
        ];

        SearchBox.Clear();
        ShowMatches();
        ClockPanel.Visibility = Visibility.Collapsed;
        PickerPanel.Visibility = Visibility.Visible;

        // 화면에 나타난 뒤에야 포커스와 스크롤이 적용된다.
        PickerPanel.UpdateLayout();
        SearchBox.Focus();
        if (ZoneList.SelectedItem is { } selected) ZoneList.ScrollIntoView(selected);
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e) => ShowMatches();

    private void ShowMatches()
    {
        var matches = _zones.Where(item => TimeZones.Matches(item.Zone, SearchBox.Text)).ToArray();
        ZoneList.ItemsSource = matches;
        ZoneList.SelectedItem = Array.Find(matches, item => item.Id == _zoneId) ?? matches.FirstOrDefault();
        NoResultText.Visibility = matches.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnPickerKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                ClosePicker();
                break;
            case Key.Enter when !IsCancelFocused():
                ApplySelection();
                break;
            case Key.Down or Key.Up when SearchBox.IsKeyboardFocused && ZoneList.Items.Count > 0:
                // 검색란에 포커스를 둔 채로 목록을 이동한다.
                var step = e.Key == Key.Down ? 1 : -1;
                ZoneList.SelectedIndex = Math.Clamp(ZoneList.SelectedIndex + step, 0, ZoneList.Items.Count - 1);
                ZoneList.ScrollIntoView(ZoneList.SelectedItem);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void OnZoneListMouseUp(object sender, MouseButtonEventArgs e)
    {
        // 스크롤 막대를 놓았을 때는 선택하지 않는다.
        if (ItemsControl.ContainerFromElement(ZoneList, (DependencyObject)e.OriginalSource) is ListBoxItem) ApplySelection();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => ClosePicker();

    private bool IsCancelFocused() => Keyboard.FocusedElement is Button;

    private void ApplySelection()
    {
        if (ZoneList.SelectedItem is not ZoneItem selected) return;
        if (selected.Id != _zoneId)
        {
            _zoneId = selected.Id;
            TimeZoneChanged?.Invoke(_zoneId);
        }

        ClosePicker();
    }

    private void ClosePicker()
    {
        PickerPanel.Visibility = Visibility.Collapsed;
        ClockPanel.Visibility = Visibility.Visible;
        Refresh();
        ClockPanel.UpdateLayout();
        ZoneButton.Focus();
    }

    private void OnAlertClick(object sender, RoutedEventArgs e)
    {
        ClockPanel.Visibility = Visibility.Collapsed;
        AlertPanel.Visibility = Visibility.Visible;
        AlertPanel.Open(_alert, TimeZones.Resolve(_zoneId), _timeProvider.GetUtcNow());
    }

    private void OnAlertPanelClosed(bool saved)
    {
        AlertPanel.Visibility = Visibility.Collapsed;
        ClockPanel.Visibility = Visibility.Visible;
        AlertButton.Tag = _alert.Enabled;
        ClockPanel.UpdateLayout();
        AlertButton.Focus();
        if (saved) AlertChanged?.Invoke();
    }

    private sealed record ZoneItem(string? Id, string Name, TimeZoneInfo Zone);
}
