using System.Windows.Threading;
using Microsoft.Win32;
using StopwatchApp.Core;

namespace StopwatchApp.Services;

/// <summary>다음 알림 시점에 맞춰 깨어나 알림을 보낸다. 화면 갱신과 무관하게 동작한다.</summary>
public sealed class AlertService : IDisposable
{
    // 알림이 멀리 있어도 이 간격으로 다시 계산해, 대기 오차나 이벤트 누락이 쌓이지 않게 한다.
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(30);

    // 시점보다 약간 먼저 깨어나 헛도는 일을 막는 여유
    private static readonly TimeSpan WakeMargin = TimeSpan.FromMilliseconds(5);

    private readonly AlertMonitor _monitor;
    private readonly Func<TimeZoneInfo> _getZone;
    private readonly Action<string, string> _notify;
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Normal);

    /// <param name="monitor">알림 판단 로직.</param>
    /// <param name="getZone">Realtime 알림을 표시할 시간대.</param>
    /// <param name="notify">제목과 본문으로 알림을 표시한다.</param>
    public AlertService(AlertMonitor monitor, Func<TimeZoneInfo> getZone, Action<string, string> notify)
    {
        _monitor = monitor;
        _getZone = getZone;
        _notify = notify;
        _timer.Tick += (_, _) => Check();
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.TimeChanged += OnTimeChanged;
    }

    /// <summary>
    /// 도달한 알림을 보내고 다음 시점을 다시 예약한다. 시작, 일시정지, 초기화처럼 상태가 바뀐 직후에 호출한다.
    /// </summary>
    public void Check()
    {
        _timer.Stop();

        var due = _monitor.TakeDue();
        if (due.Count > 0)
        {
            var (title, body) = AlertText.Compose(due, _getZone());
            _notify(title, body);
        }

        if (_monitor.UntilNext() is not { } wait) return;
        wait += WakeMargin;
        _timer.Interval = wait < MaxWait ? wait : MaxWait;
        _timer.Start();
    }

    /// <summary>알림 일정을 바꾼다. 바꾸기 전에 이미 도달한 알림은 먼저 보낸다.</summary>
    public void Update(Action<AlertMonitor> change)
    {
        Check();
        change(_monitor);
        Check();
    }

    public void Dispose()
    {
        _timer.Stop();
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        SystemEvents.TimeChanged -= OnTimeChanged;
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume) _timer.Dispatcher.BeginInvoke(Check);
    }

    private void OnTimeChanged(object? sender, EventArgs e) => _timer.Dispatcher.BeginInvoke(Check);
}
