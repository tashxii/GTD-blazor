namespace GTD;

/// <summary>日時は UTC で保存し、「日」の判定は PC の時刻で行う。</summary>
public static class Clock
{
    public static DateTime UtcDateTime(this TimeProvider time) => time.GetUtcNow().UtcDateTime;

    public static DateOnly Today(this TimeProvider time) => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    /// <summary>保存された UTC の日時を、PC の時刻での日付にする。</summary>
    public static DateOnly LocalDate(this TimeProvider time, DateTime utc) => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), time.LocalTimeZone));
}
