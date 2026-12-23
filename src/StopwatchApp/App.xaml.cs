using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using StopwatchApp.Core;
using StopwatchApp.Services;

namespace StopwatchApp;

/// <summary>객체를 조립하고 시작, 숨기기, 종료 순서를 관리한다.</summary>
public partial class App : Application
{
    private const string ActivationEventName = @"Local\StopwatchApp.Activate";
    private const int AnyProcess = -1;

    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };

    private EventWaitHandle? _activationEvent;
    private RegisteredWaitHandle? _activationWait;
    private SettingsStore _store = null!;
    private AppSettings _settings = null!;
    private ThemeService? _theme;
    private TrayService? _tray;
    private AlertService? _alerts;
    private MainWindow _window = null!;
    private bool _hideNoticeShown;
    private bool _isExiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 이름 있는 이벤트를 먼저 만든 쪽이 유일한 인스턴스이다. 나중에 실행된 쪽은 신호만 보내고 끝난다.
        _activationEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationEventName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            // 기존 인스턴스가 창을 맨 앞으로 가져올 수 있도록 전경 권한을 넘긴다.
            AllowSetForegroundWindow(AnyProcess);
            _activationEvent.Set();
            Shutdown();
            return;
        }

        _store = new SettingsStore(SettingsStore.DefaultPath);
        _settings = _store.Load();
        _saveTimer.Tick += (_, _) => SaveNow();

        _theme = new ThemeService(this);
        _theme.Apply(_settings.Theme);

        _window = new MainWindow(_settings);
        _window.HideRequested += HideToTray;
        _window.SettingsView.ThemeChanged += theme =>
        {
            _settings.Theme = theme;
            _theme.Apply(theme);
            RequestSave();
        };
        _window.SettingsView.OpacityChanged += opacity =>
        {
            _settings.Opacity = opacity;
            _window.Opacity = opacity;
            RequestSave();
        };
        _window.SettingsView.TopmostChanged += topmost =>
        {
            _settings.Topmost = topmost;
            _window.Topmost = topmost;
            RequestSave();
        };

        _tray = new TrayService();
        _tray.OpenRequested += _window.Reveal;
        _tray.ExitRequested += () =>
        {
            _isExiting = true;
            Shutdown();
        };

        StartFeatures(_tray);

        _activationWait = ThreadPool.RegisterWaitForSingleObject(
            _activationEvent, (_, _) => Dispatcher.BeginInvoke(_window.Reveal), null, Timeout.Infinite, executeOnlyOnce: false);

        _window.Show();
    }

    /// <summary>세 탭의 기능과 알림을 만들고 화면에 연결한다.</summary>
    private void StartFeatures(TrayService tray)
    {
        var realtime = _settings.Realtime;
        var stopwatch = new ElapsedClock(TimeProvider.System);
        var timer = new CountdownTimer(TimeProvider.System, TimeSpan.FromSeconds(_settings.Timer.DurationSeconds));
        var alerts = new AlertService(
            new AlertMonitor(TimeProvider.System, stopwatch, timer),
            () => TimeZones.Resolve(realtime.TimeZoneId),
            tray.ShowNotification);
        _alerts = alerts;

        void ApplyRealtimeAlert() => alerts.Update(monitor =>
            monitor.SetRealtime(realtime.Alert.AnchorUtc ?? default, realtime.Alert.ToSchedule()));
        void ApplyStopwatchAlert() => alerts.Update(monitor =>
            monitor.SetStopwatch(_settings.Stopwatch.Alert.ToSchedule()));
        void ApplyTimerAlert() => alerts.Update(monitor =>
            monitor.SetTimer(_settings.Timer.Alert.ToSchedule(timer.Duration)));

        _window.RealtimeView.Initialize(TimeProvider.System, realtime.TimeZoneId, realtime.Alert);
        _window.RealtimeView.TimeZoneChanged += id =>
        {
            realtime.TimeZoneId = id;
            RequestSave();
        };
        _window.RealtimeView.AlertChanged += ApplyRealtimeAlert;
        _window.RealtimeView.AlertChanged += RequestSave;
        SystemEvents.TimeChanged += OnSystemTimeChanged;

        _window.StopwatchView.Initialize(stopwatch, _settings.Stopwatch.Alert);
        _window.StopwatchView.StateChanged += alerts.Check;
        _window.StopwatchView.AlertChanged += ApplyStopwatchAlert;
        _window.StopwatchView.AlertChanged += RequestSave;

        _window.TimerView.Initialize(timer, _settings.Timer.Alert);
        _window.TimerView.StateChanged += alerts.Check;
        _window.TimerView.AlertChanged += ApplyTimerAlert;
        _window.TimerView.AlertChanged += RequestSave;
        _window.TimerView.DurationChanged += duration =>
        {
            // 완료 시점과 잔여 기준 알림은 타이머 길이에 따라 달라진다.
            ApplyTimerAlert();
            _settings.Timer.DurationSeconds = (int)duration.TotalSeconds;
            RequestSave();
        };

        ApplyRealtimeAlert();
        ApplyStopwatchAlert();
        ApplyTimerAlert();
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        // 로그오프나 시스템 종료에서는 숨기지 않고 WPF의 기본 동작대로 종료한다.
        _isExiting = true;
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_tray is not null)
        {
            // Shutdown은 창을 닫은 뒤 OnExit을 부르므로 창 위치는 닫힐 때 MainWindow가 보관한 값을 쓴다.
            SaveNow();
            SystemEvents.TimeChanged -= OnSystemTimeChanged;
            _alerts?.Dispose();
            _theme?.Dispose();
            _tray.Dispose();
        }

        _activationWait?.Unregister(null);
        _activationEvent?.Dispose();
        base.OnExit(e);
    }

    // 시각뿐 아니라 시스템 시간대가 바뀌었을 때도 발생한다. .NET은 시간대를 캐시하므로 비워야 반영된다.
    private void OnSystemTimeChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() =>
    {
        TimeZoneInfo.ClearCachedData();
        _window.RealtimeView.Refresh();
    });

    private void HideToTray()
    {
        // 종료 과정에서 창이 닫힐 때도 호출된다.
        if (_isExiting) return;

        _window.Hide();
        SaveNow();

        if (_hideNoticeShown) return;
        _hideNoticeShown = true;
        _tray?.ShowNotification("Stopwatch", "트레이에서 계속 실행 중입니다. 종료하려면 트레이 아이콘을 오른쪽 클릭하세요.");
    }

    // 투명도를 끄는 동안 값이 연속으로 바뀌므로, 마지막 변경 후 잠시 기다렸다가 한 번만 저장한다.
    private void RequestSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void SaveNow()
    {
        _saveTimer.Stop();
        _settings.Window = _window.LastBounds;
        _window.ShowError(_store.Save(_settings));
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllowSetForegroundWindow(int processId);
}
