using System.Windows;
using System.Windows.Threading;

namespace StopwatchApp.Views;

/// <summary>
/// 화면이 실제로 보일 때만 갱신을 반복한다. 다른 탭, 숨김, 최소화 상태에서는 멈추고 다시 보이면 즉시 갱신한다.
/// </summary>
internal sealed class DisplayRefresher
{
    private readonly FrameworkElement _view;
    private readonly Func<TimeSpan?> _refresh;
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Render);
    private Window? _window;

    /// <param name="view">갱신할 화면.</param>
    /// <param name="refresh">화면을 갱신하고 다음 갱신까지의 시간을 돌려준다. null이면 반복을 멈춘다.</param>
    public DisplayRefresher(FrameworkElement view, Func<TimeSpan?> refresh)
    {
        _view = view;
        _refresh = refresh;
        _timer.Tick += (_, _) => Refresh();
        view.IsVisibleChanged += (_, _) => Refresh();
    }

    /// <summary>지금 갱신하고 다음 갱신을 다시 예약한다. 상태가 바뀌었을 때 호출한다.</summary>
    public void Refresh()
    {
        _timer.Stop();
        if (!_view.IsVisible) return;

        if (_window is null && Window.GetWindow(_view) is { } window)
        {
            _window = window;
            window.StateChanged += (_, _) => Refresh();
        }

        // 최소화된 창의 IsVisible은 true이므로 따로 확인한다.
        if (_window?.WindowState == WindowState.Minimized) return;

        if (_refresh() is { } delay)
        {
            _timer.Interval = delay;
            _timer.Start();
        }
    }
}
