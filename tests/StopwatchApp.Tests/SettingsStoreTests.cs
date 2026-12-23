using System.IO;
using StopwatchApp.Services;

namespace StopwatchApp.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"StopwatchApp.Tests-{Guid.NewGuid():N}");
    private readonly string _path;
    private readonly SettingsStore _store;

    public SettingsStoreTests()
    {
        _path = Path.Combine(_directory, "settings.json");
        _store = new SettingsStore(_path);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        var settings = _store.Load();

        Assert.Equal(AppTheme.System, settings.Theme);
        Assert.Equal(1.0, settings.Opacity);
        Assert.False(settings.Topmost);
        Assert.Null(settings.Window);
    }

    [Fact]
    public void SaveThenLoad_RoundTripsAndOverwrites()
    {
        Assert.Null(_store.Save(new AppSettings()));
        Assert.Null(_store.Save(new AppSettings
        {
            Theme = AppTheme.Dark,
            Opacity = 0.55,
            Topmost = true,
            Window = new WindowBounds(-120.5, 40, 640, 480),
            Realtime = { TimeZoneId = "Eastern Standard Time" },
            Timer = { DurationSeconds = 90 },
        }));

        var loaded = _store.Load();

        Assert.Equal(AppTheme.Dark, loaded.Theme);
        Assert.Equal(0.55, loaded.Opacity);
        Assert.True(loaded.Topmost);
        Assert.Equal(new WindowBounds(-120.5, 40, 640, 480), loaded.Window);
        Assert.Equal("Eastern Standard Time", loaded.Realtime.TimeZoneId);
        Assert.Equal(90, loaded.Timer.DurationSeconds);
        Assert.False(File.Exists(_path + ".tmp"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"theme\": ")]
    [InlineData("{ \"theme\": \"Neon\" }")]
    [InlineData("{ \"opacity\": \"half\" }")]
    public void Load_BrokenFile_BacksUpAndReturnsDefaults(string content)
    {
        Write(content);

        var settings = _store.Load();

        Assert.Equal(AppTheme.System, settings.Theme);
        Assert.False(File.Exists(_path));
        Assert.Equal(content, File.ReadAllText(_path + ".bak"));
    }

    [Theory]
    [InlineData(0.29, 1.0)]
    [InlineData(0.3, 0.3)]
    [InlineData(1.0, 1.0)]
    [InlineData(1.01, 1.0)]
    public void Load_OpacityOutOfRange_ResetsOnlyOpacity(double stored, double expected)
    {
        Write(FormattableString.Invariant($"{{ \"theme\": \"Dark\", \"opacity\": {stored} }}"));

        var settings = _store.Load();

        Assert.Equal(expected, settings.Opacity);
        Assert.Equal(AppTheme.Dark, settings.Theme);
    }

    [Fact]
    public void Load_InvalidWindowSize_ResetsOnlyWindow()
    {
        Write("""{ "theme": "White", "window": { "left": 0, "top": 0, "width": -1, "height": 300 } }""");

        var settings = _store.Load();

        Assert.Null(settings.Window);
        Assert.Equal(AppTheme.White, settings.Theme);
    }

    [Theory]
    [InlineData(0, 600)]
    [InlineData(1, 1)]
    [InlineData(359_999, 359_999)]
    [InlineData(360_000, 600)]
    public void Load_TimerDurationOutOfRange_ResetsToDefault(int stored, int expected)
    {
        Write($$"""{ "timer": { "durationSeconds": {{stored}} } }""");

        Assert.Equal(expected, _store.Load().Timer.DurationSeconds);
    }

    [Fact]
    public void Load_NullSections_ReturnDefaults()
    {
        Write("""{ "theme": "Dark", "realtime": null, "timer": null }""");

        var settings = _store.Load();

        Assert.Equal(AppTheme.Dark, settings.Theme);
        Assert.Null(settings.Realtime.TimeZoneId);
        Assert.Equal(600, settings.Timer.DurationSeconds);
    }

    [Fact]
    public void Alerts_RoundTrip()
    {
        var anchor = new DateTimeOffset(2026, 12, 23, 0, 0, 0, TimeSpan.Zero);
        var settings = new AppSettings();
        settings.Realtime.Alert = new RealtimeAlertSettings { Enabled = true, AnchorUtc = anchor, IntervalSeconds = 1500 };
        settings.Stopwatch.Alert.PointsSeconds = [60, 120];
        settings.Timer.Alert = new TimerAlertSettings { Enabled = true, Mode = AlertMode.Points, PointsSeconds = [30], PointBasis = PointBasis.Elapsed };
        Assert.Null(_store.Save(settings));

        var loaded = _store.Load();

        Assert.True(loaded.Realtime.Alert.Enabled);
        Assert.Equal(anchor, loaded.Realtime.Alert.AnchorUtc);
        Assert.Equal(1500, loaded.Realtime.Alert.IntervalSeconds);
        Assert.Equal([60, 120], loaded.Stopwatch.Alert.PointsSeconds);
        Assert.Equal(AlertMode.Points, loaded.Timer.Alert.Mode);
        Assert.Equal(PointBasis.Elapsed, loaded.Timer.Alert.PointBasis);
        Assert.Equal(TimeSpan.FromSeconds(30), loaded.Timer.Alert.ToSchedule(TimeSpan.FromMinutes(1))!.NextAfter(TimeSpan.Zero));
    }

    [Fact]
    public void Load_InvalidAlertValues_NeverProduceInvalidSchedule()
    {
        var tooMany = string.Join(",", Enumerable.Range(1, 21));
        Write($$"""
            {
              "realtime": { "alert": { "enabled": true, "intervalSeconds": 5 } },
              "stopwatch": { "alert": { "enabled": true, "intervalSeconds": 86401, "pointsSeconds": [30, -1, 30, 10] } },
              "timer": { "alert": { "enabled": true, "mode": "Points", "pointsSeconds": [{{tooMany}}] } }
            }
            """);

        var settings = _store.Load();

        // 기준 시각이 없으면 켜져 있어도 알릴 수 없다.
        Assert.Equal(3600, settings.Realtime.Alert.IntervalSeconds);
        Assert.Null(settings.Realtime.Alert.ToSchedule());
        Assert.Equal(600, settings.Stopwatch.Alert.IntervalSeconds);
        Assert.Equal([10, 30], settings.Stopwatch.Alert.PointsSeconds);
        Assert.NotNull(settings.Stopwatch.Alert.ToSchedule());
        Assert.Empty(settings.Timer.Alert.PointsSeconds);
        Assert.NotNull(settings.Timer.Alert.ToSchedule(TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public void Save_WhenFileCannotBeReplaced_ReturnsMessage()
    {
        // 같은 이름의 폴더가 있으면 파일로 교체할 수 없다.
        Directory.CreateDirectory(_path);

        Assert.NotNull(_store.Save(new AppSettings()));
    }

    private void Write(string content)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(_path, content);
    }
}
