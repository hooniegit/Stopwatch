namespace StopwatchApp.Services;

public enum AppTheme
{
    System,
    White,
    Dark,
}

/// <summary>settings.json에 저장되는 사용자 설정.</summary>
public sealed class AppSettings
{
    public const double MinOpacity = 0.3;
    public const double MaxOpacity = 1.0;

    public AppTheme Theme { get; set; } = AppTheme.System;

    public double Opacity { get; set; } = MaxOpacity;

    /// <summary>창을 다른 창보다 항상 앞에 표시할지 여부.</summary>
    public bool Topmost { get; set; }

    /// <summary>마지막 창 위치와 크기(DIP). 저장된 적이 없으면 null이다.</summary>
    public WindowBounds? Window { get; set; }

    public RealtimeSettings Realtime { get; set; } = new();

    public StopwatchSettings Stopwatch { get; set; } = new();

    public TimerSettings Timer { get; set; } = new();
}

public sealed class RealtimeSettings
{
    /// <summary>표시할 시간대 ID. null이면 시스템 시간대를 따른다.</summary>
    public string? TimeZoneId { get; set; }

    public RealtimeAlertSettings Alert { get; set; } = new();
}

public sealed class StopwatchSettings
{
    public ElapsedAlertSettings Alert { get; set; } = new();
}

public sealed class TimerSettings
{
    public const int DefaultDurationSeconds = 10 * 60;

    /// <summary>입력할 수 있는 최댓값 99:59:59.</summary>
    public const int MaxDurationSeconds = (100 * 60 * 60) - 1;

    public int DurationSeconds { get; set; } = DefaultDurationSeconds;

    public TimerAlertSettings Alert { get; set; } = new();
}

public sealed record WindowBounds(double Left, double Top, double Width, double Height);
