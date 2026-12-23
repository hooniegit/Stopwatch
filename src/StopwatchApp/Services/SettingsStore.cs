using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StopwatchApp.Services;

/// <summary>설정 파일을 읽고, 검증하고, 저장한다.</summary>
public sealed class SettingsStore(string path)
{
    private const double MaxWindowCoordinate = 100_000;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
    };

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StopwatchApp", "settings.json");

    /// <summary>설정을 읽는다. 읽을 수 없으면 기본값을 돌려주며, 형식이 깨진 파일은 .bak으로 옮긴다.</summary>
    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(path)) return new AppSettings();
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllBytes(path), JsonOptions);
            return Normalize(settings ?? new AppSettings());
        }
        catch (JsonException)
        {
            BackUpBrokenFile();
            return new AppSettings();
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            // 설정을 못 읽어도 앱은 떠야 한다. 이후 저장에도 실패하면 그때 화면에 알린다.
            return new AppSettings();
        }
    }

    /// <summary>설정을 저장한다. 저장 중 종료되어도 기존 파일이 깨지지 않도록 임시 파일을 거쳐 교체한다.</summary>
    /// <returns>실패하면 사용자에게 보여 줄 메시지, 성공하면 null.</returns>
    public string? Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temporaryPath = path + ".tmp";
            File.WriteAllBytes(temporaryPath, JsonSerializer.SerializeToUtf8Bytes(settings, JsonOptions));
            File.Move(temporaryPath, path, overwrite: true);
            return null;
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            return $"설정을 저장하지 못했습니다. {ex.Message}";
        }
    }

    private static AppSettings Normalize(AppSettings settings)
    {
        if (settings.Opacity is not (>= AppSettings.MinOpacity and <= AppSettings.MaxOpacity))
            settings.Opacity = AppSettings.MaxOpacity;

        if (settings.Window is { } window && !IsUsable(window))
            settings.Window = null;

        // 파일에 null이 적혀 있으면 기본값 대신 null이 들어온다.
        settings.Realtime ??= new RealtimeSettings();
        settings.Stopwatch ??= new StopwatchSettings();
        settings.Timer ??= new TimerSettings();
        settings.Realtime.Alert ??= new RealtimeAlertSettings();
        settings.Stopwatch.Alert ??= new ElapsedAlertSettings();
        settings.Timer.Alert ??= new TimerAlertSettings();

        settings.Realtime.Alert.Normalize();
        settings.Stopwatch.Alert.Normalize();
        settings.Timer.Alert.Normalize();

        if (settings.Timer.DurationSeconds is not (> 0 and <= TimerSettings.MaxDurationSeconds))
            settings.Timer.DurationSeconds = TimerSettings.DefaultDurationSeconds;

        return settings;
    }

    private static bool IsUsable(WindowBounds bounds) =>
        Math.Abs(bounds.Left) <= MaxWindowCoordinate
        && Math.Abs(bounds.Top) <= MaxWindowCoordinate
        && bounds.Width is > 0 and <= MaxWindowCoordinate
        && bounds.Height is > 0 and <= MaxWindowCoordinate;

    private void BackUpBrokenFile()
    {
        try
        {
            File.Move(path, path + ".bak", overwrite: true);
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            // 백업은 편의 기능이므로 실패해도 기본값으로 계속 시작한다.
        }
    }

    private static bool IsFileError(Exception ex) => ex is IOException or UnauthorizedAccessException;
}
