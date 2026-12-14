using GTD.Tasks;

namespace GTD.Tests;

public class TaskItemTests
{
    private static readonly DateTime Start = new(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = Start.AddDays(3);

    [Fact]
    public void 新しいタスクはInboxに入る()
    {
        var task = new TaskItem("  牛乳を買う ", Start);

        Assert.Equal(TaskState.Inbox, task.State);
        Assert.Equal("牛乳を買う", task.Title);
        Assert.Equal(Start, task.CreatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void タイトルは必須(string title) =>
        Assert.Throws<ArgumentException>(() => new TaskItem(title, Start));

    [Theory]
    [InlineData(TaskState.Inbox)]
    [InlineData(TaskState.Next)]
    [InlineData(TaskState.Waiting)]
    [InlineData(TaskState.Someday)]
    public void 完了を取り消すと元の状態に戻る(TaskState before)
    {
        var task = new TaskItem("a", Start);
        task.MoveTo(before, Start);

        task.MoveTo(TaskState.Done, Later);
        Assert.Equal(Later, task.CompletedAt);

        task.Reopen();
        Assert.Equal(before, task.State);
        Assert.Null(task.CompletedAt);
        Assert.Null(task.StateBeforeDone);
    }

    [Fact]
    public void 完了を取り消すと連絡待ちの相手と日数も戻る()
    {
        var task = new TaskItem("a", Start);
        task.MoveTo(TaskState.Waiting, Start);
        task.SetWaitingFor("佐藤さん");

        task.MoveTo(TaskState.Done, Later);
        task.Reopen();

        Assert.Equal("佐藤さん", task.WaitingFor);
        Assert.Equal(Start, task.WaitingSince);
    }

    [Fact]
    public void 連絡待ちから外して戻すと待ち日数を数え直す()
    {
        var task = new TaskItem("a", Start);
        task.MoveTo(TaskState.Waiting, Start);
        task.SetWaitingFor("佐藤さん");

        task.MoveTo(TaskState.Next, Start);
        Assert.Null(task.WaitingFor);
        Assert.Null(task.WaitingSince);

        task.MoveTo(TaskState.Waiting, Later);
        Assert.Equal(Later, task.WaitingSince);
    }

    [Fact]
    public void 連絡待ちのまま保存しても待ち日数は変わらない()
    {
        var task = new TaskItem("a", Start);
        task.MoveTo(TaskState.Waiting, Start);

        task.MoveTo(TaskState.Waiting, Later);

        Assert.Equal(Start, task.WaitingSince);
    }

    [Fact]
    public void 連絡待ち以外では待っている相手を持たない()
    {
        var task = new TaskItem("a", Start);

        task.SetWaitingFor("佐藤さん");

        Assert.Null(task.WaitingFor);
    }
}
