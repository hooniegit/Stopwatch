namespace StopwatchApp.Core;

/// <summary>시간대 조회, 검색, 표시 이름.</summary>
public static class TimeZones
{
    /// <summary>ID에 해당하는 시간대. null이거나 이 PC에 없는 ID이면 시스템 시간대를 돌려준다.</summary>
    public static TimeZoneInfo Resolve(string? id) =>
        id is not null && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : TimeZoneInfo.Local;

    /// <summary>
    /// 해당 시점의 실제 오프셋을 붙인 이름. 예: (UTC-04:00) 동부 표준시 (미국과 캐나다)
    /// </summary>
    /// <remarks>Windows가 주는 이름에는 표준시 오프셋이 고정되어 있어 서머타임 기간에 맞지 않으므로 바꿔 붙인다.</remarks>
    public static string Label(TimeZoneInfo zone, DateTimeOffset at)
    {
        var offset = zone.GetUtcOffset(at);
        var sign = offset < TimeSpan.Zero ? '-' : '+';
        return $"(UTC{sign}{offset:hh\\:mm}) {NameWithoutOffset(zone)}";
    }

    /// <summary>
    /// 이름, Windows ID, IANA ID 중 하나에 모든 검색어가 들어 있는지 확인한다.
    /// 한글 Windows의 이름에는 영문 도시명이 없으므로 IANA ID(Asia/Seoul)도 함께 찾는다.
    /// </summary>
    public static bool Matches(TimeZoneInfo zone, string query)
    {
        TimeZoneInfo.TryConvertWindowsIdToIanaId(zone.Id, out var ianaId);
        var text = $"{zone.DisplayName} {zone.Id} {ianaId?.Replace('_', ' ')}";
        return query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .All(word => text.Contains(word, StringComparison.CurrentCultureIgnoreCase));
    }

    /// <summary>해당 시간대의 현지 시각을 실제 순간으로 바꾼다.</summary>
    /// <returns>서머타임 시작으로 건너뛰어 존재하지 않는 시각이면 false. 두 번 나타나는 시각은 표준시로 해석한다.</returns>
    public static bool TryToInstant(DateTime local, TimeZoneInfo zone, out DateTimeOffset instant)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        instant = default;
        if (zone.IsInvalidTime(local)) return false;
        instant = new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
        return true;
    }

    private static string NameWithoutOffset(TimeZoneInfo zone)
    {
        var name = zone.DisplayName;
        var end = name.StartsWith("(UTC", StringComparison.Ordinal) ? name.IndexOf(") ", StringComparison.Ordinal) : -1;
        return end < 0 ? name : name[(end + 2)..];
    }
}
