using GTD.Tasks;

namespace GTD.Tests;

public sealed class TaskServiceTests : TestDatabase
{
    [Fact]
    public async Task 締め切りは期限切れと今日と7日以内に分かれる()
    {
        foreach (var offset in new[] { -10, -1, 0, 1, 7, 8 })
        {
            await AddAsync($"{offset}", due: Today.AddDays(offset));
        }
        await AddAsync("締め切りなし");

        Assert.Equal(["-10", "-1"], await TitlesAsync(TaskFilter.DueIn(DueBucket.Overdue)));
        Assert.Equal(["0"], await TitlesAsync(TaskFilter.DueIn(DueBucket.Today)));
        Assert.Equal(["1", "7"], await TitlesAsync(TaskFilter.DueIn(DueBucket.Week)));

        var counts = await Tasks.CountAsync();
        Assert.Equal(2, counts.Due[DueBucket.Overdue]);
        Assert.Equal(1, counts.Due[DueBucket.Today]);
        Assert.Equal(2, counts.Due[DueBucket.Week]);
    }

    [Fact]
    public async Task 締め切りの件数は未完了をすべて数え完了は数えない()
    {
        foreach (var state in Enum.GetValues<TaskState>())
        {
            await AddAsync($"{state}", state, Today);
        }

        var counts = await Tasks.CountAsync();

        Assert.Equal(4, counts.Due[DueBucket.Today]);
        Assert.Equal(1, counts.ByState[TaskState.Waiting]);
    }

    [Fact]
    public async Task 今日はUTCではなくPCの時刻で決まる()
    {
        // UTCでは12/14の15:30、日本時間では12/15の0:30。
        Time.UtcNow = new DateTimeOffset(2026, 12, 14, 15, 30, 0, TimeSpan.Zero);
        await AddAsync("a", due: new DateOnly(2026, 12, 14));

        Assert.Equal(["a"], await TitlesAsync(TaskFilter.DueIn(DueBucket.Overdue)));
    }

    [Fact]
    public async Task 締め切りの近い順で締め切りなしは後ろに古い順()
    {
        await AddAsync("なし1");
        await AddAsync("遠い", due: Today.AddDays(30));
        await AddAsync("なし2");
        await AddAsync("近い", due: Today.AddDays(2));

        var titles = (await Tasks.ListAsync(TaskFilter.In(TaskState.Inbox))).Select(t => t.Title);

        Assert.Equal(["近い", "遠い", "なし1", "なし2"], titles);
    }

    [Fact]
    public async Task 連絡待ちは締め切りに関係なく待ち日数の長い順()
    {
        await AddAsync("長い", TaskState.Waiting);
        Time.UtcNow = Time.UtcNow.AddDays(1);
        await AddAsync("短い", TaskState.Waiting, Today);

        var titles = (await Tasks.ListAsync(TaskFilter.In(TaskState.Waiting))).Select(t => t.Title);

        Assert.Equal(["長い", "短い"], titles);
    }

    [Fact]
    public async Task 完了は完了日の新しい順()
    {
        await AddAsync("先に完了", TaskState.Done);
        Time.UtcNow = Time.UtcNow.AddDays(1);
        await AddAsync("後に完了", TaskState.Done);

        var titles = (await Tasks.ListAsync(TaskFilter.In(TaskState.Done))).Select(t => t.Title);

        Assert.Equal(["後に完了", "先に完了"], titles);
    }

    [Fact]
    public async Task 削除済みのタスクへの操作は何もしない()
    {
        var id = await AddAsync("a");
        await Tasks.DeleteAsync(id);

        await Tasks.MoveAsync(id, TaskState.Done);

        Assert.Empty(await Tasks.ListAsync(TaskFilter.In(TaskState.Inbox)));
        Assert.Empty(await Tasks.ListAsync(TaskFilter.In(TaskState.Done)));
    }
}
