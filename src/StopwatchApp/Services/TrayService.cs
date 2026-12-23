using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace StopwatchApp.Services;

/// <summary>트레이 아이콘의 수명, 메뉴, Windows 알림을 관리한다.</summary>
public sealed partial class TrayService : IDisposable
{
    // Windows Vista 이후 표시 시간은 시스템 설정을 따르므로 이 값은 무시된다.
    private const int IgnoredTimeout = 5000;

    private const int PopupStyle = unchecked((int)0x80000000);
    private const int ToolWindowStyle = 0x00000080;

    private readonly System.Drawing.Icon _icon;
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly ContextMenu _menu;
    private readonly HwndSource _menuOwner;

    public TrayService()
    {
        var resource = Application.GetResourceStream(new Uri("/StopwatchApp;component/Assets/app.ico", UriKind.Relative));
        using (var stream = resource.Stream)
        {
            _icon = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
        }

        _menuOwner = new HwndSource(new HwndSourceParameters("StopwatchApp.TrayMenuOwner", 0, 0)
        {
            WindowStyle = PopupStyle,
            ExtendedWindowStyle = ToolWindowStyle,
        });
        _menu = new ContextMenu { Placement = PlacementMode.MousePoint };
        AddMenuItem("열기", () => OpenRequested?.Invoke());
        AddMenuItem("종료", () => ExitRequested?.Invoke());

        _notifyIcon = new Forms.NotifyIcon { Icon = _icon, Text = "Stopwatch", Visible = true };
        _notifyIcon.MouseClick += OnMouseClick;
        _notifyIcon.BalloonTipClicked += (_, _) => OpenRequested?.Invoke();
    }

    public event Action? OpenRequested;

    public event Action? ExitRequested;

    public void ShowNotification(string title, string text) =>
        _notifyIcon.ShowBalloonTip(IgnoredTimeout, title, text, Forms.ToolTipIcon.None);

    public void Dispose()
    {
        _menu.IsOpen = false;
        _menuOwner.Dispose();

        // 해제하지 않으면 마우스를 올릴 때까지 트레이에 아이콘이 남는다.
        _notifyIcon.Dispose();
        _icon.Dispose();
    }

    private void AddMenuItem(string header, Action action)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => action();
        _menu.Items.Add(item);
    }

    private void OnMouseClick(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button == Forms.MouseButtons.Left) OpenRequested?.Invoke();
        else if (e.Button == Forms.MouseButtons.Right) OpenMenu();
    }

    private void OpenMenu()
    {
        // 이 앱이 전경이어야 바깥을 클릭했을 때 메뉴가 닫힌다. 메뉴를 연 뒤 메뉴 창을 전경으로 만들면
        // 직전 창이 비활성화되면서 WPF가 메뉴를 닫으므로, 보이지 않는 창을 먼저 전경으로 만들고 연다.
        SetForegroundWindow(_menuOwner.Handle);
        _menu.IsOpen = true;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(IntPtr window);
}
