using GTD.Tasks;

namespace GTD.Tests;

public sealed class ReviewServiceTests : TestDatabase
{
    [Fact]
    public async Task 初回は完了したすべてが対象()
    {
        await AddAsync("昔", TaskState.Done);
        Time.UtcNow = Time.UtcNow.AddDays(100);
        await AddAsync("最近", TaskState.Done);
        await AddAsync("未完了", TaskState.Next);

        Assert.Null(await Reviews.LastAsync());
        Assert.Equal(["最近", "昔"], await TitlesAsync(TaskFilter.Completed(null)));
    }

    [Fact]
    public async Task 前回のレビュー以降に完了したものだけが対象()
    {
        await AddAsync("前回まで", TaskState.Done);
        await Reviews.FinishAsync(null);
        Time.UtcNow = Time.UtcNow.AddDays(15);
        await AddAsync("今回", TaskState.Done);

        var last = await Reviews.LastAsync();

        Assert.Equal(["今回"], await TitlesAsync(TaskFilter.Completed(last!.FinishedAt)));
    }

    [Fact]
    public async Task 過去のレビューはそれぞれの期間の完了とメモを見返せる()
    {
        await AddAsync("a", TaskState.Done);
        Time.UtcNow = Time.UtcNow.AddMinutes(1);
        await AddAsync("b", TaskState.Done);
        await Reviews.FinishAsync(" よく進んだ ");
        Time.UtcNow = Time.UtcNow.AddDays(7);
        await AddAsync("c", TaskState.Done);
        await Reviews.FinishAsync("  ");
        Time.UtcNow = Time.UtcNow.AddDays(1);
        await AddAsync("d", TaskState.Done);

        var reviews = await Reviews.ListAsync();

        Assert.Equal([1, 2], reviews.Select(r => r.CompletedCount));
        Assert.Equal([null, "よく進んだ"], reviews.Select(r => r.Review.Memo));
        Assert.Equal(["c"], await TitlesAsync(reviews[0].Completed));
        Assert.Equal(["b", "a"], await TitlesAsync(reviews[1].Completed));
    }

    [Fact]
    public async Task 前回からの日数は24時間ではなく日付で数える()
    {
        Assert.Null(await Reviews.DaysSinceLastAsync());

        // 日本時間の 12/14 23:50 に実施し、12/15 0:10 に見る。
        Time.UtcNow = new DateTimeOffset(2026, 12, 14, 14, 50, 0, TimeSpan.Zero);
        await Reviews.FinishAsync(null);
        Assert.Equal(0, await Reviews.DaysSinceLastAsync());

        Time.UtcNow = Time.UtcNow.AddMinutes(20);
        Assert.Equal(1, await Reviews.DaysSinceLastAsync());
    }
}
