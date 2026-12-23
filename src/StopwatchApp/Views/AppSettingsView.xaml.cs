using System.Windows;
using System.Windows.Controls;
using StopwatchApp.Services;

namespace StopwatchApp.Views;

/// <summary>앱 설정 화면. 값이 바뀌면 이벤트로 알리고 적용과 저장은 App이 맡는다.</summary>
public partial class AppSettingsView : UserControl
{
    public AppSettingsView() => InitializeComponent();

    public event Action<AppTheme>? ThemeChanged;

    /// <summary>0.3~1.0 범위의 창 투명도.</summary>
    public event Action<double>? OpacityChanged;

    /// <summary>항상 맨 앞에 표시할지 여부.</summary>
    public event Action<bool>? TopmostChanged;

    public event Action? CloseRequested;

    /// <summary>저장된 값을 화면에 채운다. 채우는 동안에는 변경 이벤트가 발생하지 않는다.</summary>
    public void Initialize(AppSettings settings)
    {
        foreach (var (choice, theme) in new[]
                 {
                     (SystemChoice, AppTheme.System), (WhiteChoice, AppTheme.White), (DarkChoice, AppTheme.Dark),
                 })
        {
            choice.IsChecked = settings.Theme == theme;
            choice.Checked += (_, _) => ThemeChanged?.Invoke(theme);
        }

        OpacitySlider.Value = settings.Opacity * 100;
        OpacitySlider.ValueChanged += (_, e) => OpacityChanged?.Invoke(e.NewValue / 100);

        TopmostBox.IsChecked = settings.Topmost;
        TopmostBox.Checked += (_, _) => TopmostChanged?.Invoke(true);
        TopmostBox.Unchecked += (_, _) => TopmostChanged?.Invoke(false);
    }

    private void OnDoneClick(object sender, RoutedEventArgs e) => CloseRequested?.Invoke();
}
