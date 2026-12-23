using System.Windows;
using System.Windows.Controls;
using StopwatchApp.Services;

namespace StopwatchApp.Tests;

public class ThemeTests
{
    [Theory]
    [InlineData(AppTheme.System, 0, AppTheme.Dark)]
    [InlineData(AppTheme.System, 1, AppTheme.White)]
    [InlineData(AppTheme.System, null, AppTheme.White)]
    [InlineData(AppTheme.Dark, 1, AppTheme.Dark)]
    [InlineData(AppTheme.White, 0, AppTheme.White)]
    public void Resolve_FollowsWindowsOnlyWhenSystemIsSelected(AppTheme selected, int? windowsValue, AppTheme expected) =>
        Assert.Equal(expected, ThemeService.Resolve(selected, windowsValue));

    [Fact]
    public void BothThemes_DefineSameKeys()
    {
        var (white, dark) = Sta.Run(() => (LoadKeys("White"), LoadKeys("Dark")));

        Assert.NotEmpty(white);
        Assert.Equal(white, dark);
    }

    [Fact]
    public void TabControl_ExposesSelectedContentToAccessibilityTools()
    {
        var found = Sta.Run(() =>
        {
            var tabs = new TabControl { Style = (Style)Load("Controls")[typeof(TabControl)] };
            tabs.ApplyTemplate();
            return tabs.Template.FindName("PART_SelectedContentHost", tabs) is ContentPresenter;
        });

        Assert.True(found);
    }

    private static string[] LoadKeys(string theme) => Load(theme).Keys.Cast<string>().Order().ToArray();

    private static ResourceDictionary Load(string name) =>
        (ResourceDictionary)Application.LoadComponent(new Uri($"/StopwatchApp;component/Themes/{name}.xaml", UriKind.Relative));
}
