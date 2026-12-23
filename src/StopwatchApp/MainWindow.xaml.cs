using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using StopwatchApp.Services;
using Screen = System.Windows.Forms.Screen;

namespace StopwatchApp;

/// <summary>창 틀과 탭. 닫기 요청은 종료가 아니라 숨기기로 처리한다.</summary>
public partial class MainWindow : Window
{
    private const int WmGetMinMaxInfo = 0x0024;

    // 창을 끌어 옮길 수 있으려면 제목 표시줄이 화면에 이만큼은 보여야 한다(물리 픽셀).
    private const int MinVisibleTitleWidth = 100;
    private const int MinVisibleTitleHeight = 20;

    private WindowBounds? _lastBounds;

    public MainWindow(AppSettings settings)
    {
        InitializeComponent();

        Opacity = settings.Opacity;
        Topmost = settings.Topmost;
        SettingsView.Initialize(settings);
        SettingsView.CloseRequested += () => SettingsButton.IsChecked = false;

        _lastBounds = settings.Window;
        if (settings.Window is { } bounds)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            (Left, Top, Width, Height) = (bounds.Left, bounds.Top, bounds.Width, bounds.Height);
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
    }

    public event Action? HideRequested;

    /// <summary>최대화나 최소화가 아닌 상태의 창 위치와 크기.</summary>
    public WindowBounds? LastBounds
    {
        get
        {
            CaptureBounds();
            return _lastBounds;
        }
    }

    /// <summary>숨겨졌거나 최소화된 창을 다시 열어 맨 앞으로 가져온다.</summary>
    public void Reveal()
    {
        Show();
        if (WindowState == WindowState.Minimized) SystemCommands.RestoreWindow(this);
        Activate();
    }

    /// <summary>창 아래쪽에 오류를 표시한다. null이면 지운다.</summary>
    public void ShowError(string? message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(handle)!.AddHook(WindowProc);
        if (!IsTitleBarReachable(handle)) MoveToPrimaryScreenCenter();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);

        // 앱이 종료되는 중에는 WPF가 Cancel을 무시하고 창을 닫는다.
        CaptureBounds();
        e.Cancel = true;
        HideRequested?.Invoke();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key == Key.Escape && SettingsButton.IsChecked == true)
        {
            SettingsButton.IsChecked = false;
            e.Handled = true;
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void CaptureBounds()
    {
        var bounds = RestoreBounds;
        if (!bounds.IsEmpty) _lastBounds = new WindowBounds(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
    }

    private static bool IsTitleBarReachable(IntPtr handle)
    {
        if (!GetWindowRect(handle, out var window)) return true;
        var title = System.Drawing.Rectangle.FromLTRB(
            window.Left, window.Top, window.Right, window.Top + (2 * MinVisibleTitleHeight));
        return Screen.AllScreens.Any(screen =>
        {
            var visible = System.Drawing.Rectangle.Intersect(screen.WorkingArea, title);
            return visible.Width >= MinVisibleTitleWidth && visible.Height >= MinVisibleTitleHeight;
        });
    }

    private void MoveToPrimaryScreenCenter()
    {
        var area = SystemParameters.WorkArea;
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        Left = area.Left + ((area.Width - Width) / 2);
        Top = area.Top + ((area.Height - Height) / 2);
    }

    // 표준 창 틀이 없는 창은 최대화하면 작업 표시줄까지 덮으므로, 최대화 영역을 작업 영역으로 제한한다.
    private static IntPtr WindowProc(IntPtr handle, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmGetMinMaxInfo)
        {
            var screen = Screen.FromHandle(handle);
            var info = Marshal.PtrToStructure<MinMaxInfo>(lParam);
            info.MaxPosition.X = screen.WorkingArea.Left - screen.Bounds.Left;
            info.MaxPosition.Y = screen.WorkingArea.Top - screen.Bounds.Top;
            info.MaxSize.X = screen.WorkingArea.Width;
            info.MaxSize.Y = screen.WorkingArea.Height;
            Marshal.StructureToPtr(info, lParam, fDeleteOld: false);

            // handled를 설정하지 않아야 WPF가 이어서 MinWidth와 MinHeight를 적용한다.
        }

        return IntPtr.Zero;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(IntPtr handle, out NativeRect rect);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public NativePoint Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize;
    }
}
