using GTD.Tasks;

namespace GTD.Tests;

public sealed class ProjectServiceTests : TestDatabase
{
    [Theory]
    [InlineData(TaskState.Inbox)]
    [InlineData(TaskState.Next)]
    [InlineData(TaskState.Waiting)]
    [InlineData(TaskState.Someday)]
    public async Task 未完了のタスクが残っていると完了にできない(TaskState state)
    {
        var id = await AddProjectAsync("引っ越し");
        var task = await AddAsync("a", state, projectId: id);

        Assert.False(await Projects.CompleteAsync(id));
        Assert.Null((await Projects.FindAsync(id))!.CompletedAt);

        await Tasks.MoveAsync(task, TaskState.Done);
        Assert.True(await Projects.CompleteAsync(id));
        Assert.NotNull((await Projects.FindAsync(id))!.CompletedAt);
    }

    [Fact]
    public async Task 完了したプロジェクトのタスクを未完了に戻すとプロジェクトも戻る()
    {
        var id = await AddProjectAsync("引っ越し");
        var task = await AddAsync("a", TaskState.Done, projectId: id);
        await Projects.CompleteAsync(id);

        await Tasks.ReopenAsync(task);

        Assert.Null((await Projects.FindAsync(id))!.CompletedAt);
    }

    [Fact]
    public async Task 完了したタスクを編集してもプロジェクトは完了のまま()
    {
        var id = await AddProjectAsync("引っ越し");
        var task = await AddAsync("a", TaskState.Done, projectId: id);
        await Projects.CompleteAsync(id);

        await Tasks.UpdateAsync(task, new TaskEdit { Title = "b", State = TaskState.Done, ProjectId = id });

        Assert.NotNull((await Projects.FindAsync(id))!.CompletedAt);
    }

    [Fact]
    public async Task 削除してもタスクは残りプロジェクトなしになる()
    {
        var id = await AddProjectAsync("引っ越し");
        await AddAsync("a", TaskState.Next, projectId: id);

        await Projects.DeleteAsync(id);

        var task = Assert.Single(await Tasks.ListAsync(TaskFilter.In(TaskState.Next)));
        Assert.Null(task.ProjectId);
        Assert.Null(task.Project);
    }

    [Fact]
    public async Task 削除済みのプロジェクトを選んで保存するとプロジェクトなしになる()
    {
        var id = await AddProjectAsync("引っ越し");
        await Projects.DeleteAsync(id);

        await AddAsync("a", projectId: id);

        Assert.Null(Assert.Single(await Tasks.ListAsync(TaskFilter.In(TaskState.Inbox))).ProjectId);
    }

    [Fact]
    public async Task 次にやることがない進行中のプロジェクトだけが点検の対象()
    {
        await AddProjectAsync("空");
        await AddAsync("w", TaskState.Waiting, projectId: await AddProjectAsync("連絡待ちだけ"));
        await AddAsync("n", TaskState.Next, projectId: await AddProjectAsync("次がある"));
        await Projects.CompleteAsync(await AddProjectAsync("完了済み"));

        var stalled = (await Projects.ListAsync()).Where(p => p.IsStalled).Select(p => p.Name);

        Assert.Equal(["空", "連絡待ちだけ"], stalled);
    }

    [Fact]
    public async Task プロジェクトのタスクは未完了が先で完了が後ろ()
    {
        var id = await AddProjectAsync("引っ越し");
        await AddAsync("完了", TaskState.Done, Today, id);
        await AddAsync("締め切りなし", TaskState.Next, projectId: id);
        await AddAsync("締め切りあり", TaskState.Someday, Today, id);
        await AddAsync("別");

        Assert.Equal(["締め切りあり", "締め切りなし", "完了"], await TitlesAsync(TaskFilter.InProject(id)));
    }
}
