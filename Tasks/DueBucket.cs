namespace GTD.Tasks;

public enum DueBucket
{
    Overdue,
    Today,
    Week,
}

public static class DueBucketExtensions
{
    public static string Label(this DueBucket bucket) => bucket switch
    {
        DueBucket.Overdue => "期限切れ",
        DueBucket.Today => "今日が締め切り",
        DueBucket.Week => "7日以内に締め切り",
        _ => throw new ArgumentOutOfRangeException(nameof(bucket)),
    };

    /// <summary>締め切り日の範囲(両端を含む)。Week は明日から7日後まで。</summary>
    public static (DateOnly From, DateOnly To) Range(this DueBucket bucket, DateOnly today) => bucket switch
    {
        DueBucket.Overdue => (DateOnly.MinValue, today.AddDays(-1)),
        DueBucket.Today => (today, today),
        DueBucket.Week => (today.AddDays(1), today.AddDays(7)),
        _ => throw new ArgumentOutOfRangeException(nameof(bucket)),
    };
}
