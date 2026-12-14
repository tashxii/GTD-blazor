namespace GTD.Reviews;

/// <summary>実施済みの週次レビュー。</summary>
public class Review
{
    private Review() { }

    public Review(string? memo, DateTime utcNow)
    {
        Memo = string.IsNullOrWhiteSpace(memo) ? null : memo.Trim();
        FinishedAt = utcNow;
    }

    public int Id { get; private set; }
    public DateTime FinishedAt { get; private set; }
    public string? Memo { get; private set; }
}
