using System.Windows;
using Microsoft.Win32;

namespace StopwatchApp.Services;

/// <summary>선택한 테마의 색상 사전을 적용하고, System이면 Windows 앱 테마 변경을 따라간다.</summary>
public sealed class ThemeService : IDisposable
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    // App.xaml에서 색상 사전이 놓인 위치
    private const int ColorDictionaryIndex = 0;

    private readonly Application _application;
    private AppTheme _selected;
    private AppTheme? _applied;

    public ThemeService(Application application)
    {
        _application = application;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    public void Apply(AppTheme theme)
    {
        _selected = theme;
        ApplyEffectiveTheme();
    }

    /// <summary>실제로 적용할 테마(White 또는 Dark)를 정한다.</summary>
    public static AppTheme Resolve(AppTheme selected, object? appsUseLightTheme) => selected switch
    {
        AppTheme.System => appsUseLightTheme is 0 ? AppTheme.Dark : AppTheme.White,
        _ => selected,
    };

    public void Dispose() => SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e) =>
        _application.Dispatcher.BeginInvoke(ApplyEffectiveTheme);

    private void ApplyEffectiveTheme()
    {
        var theme = Resolve(_selected, ReadAppsUseLightTheme());
        if (theme == _applied) return;

        _application.Resources.MergedDictionaries[ColorDictionaryIndex] = new ResourceDictionary
        {
            Source = new Uri($"/StopwatchApp;component/Themes/{theme}.xaml", UriKind.Relative),
        };
        _applied = theme;
    }

    private static object? ReadAppsUseLightTheme()
    {
        using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
        return key?.GetValue("AppsUseLightTheme");
    }
}
