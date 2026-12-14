using GTD.Data;
using Microsoft.EntityFrameworkCore;

namespace GTD.Tasks;

public record DashboardCounts(
    IReadOnlyDictionary<DueBucket, int> Due,
    IReadOnlyDictionary<TaskState, int> ByState);

/// <summary>
/// 操作ごとに DbContext を作る。対象が(別の端末などで)削除済みの場合、更新系は何もしない。
/// </summary>
public class TaskService(IDbContextFactory<GtdDbContext> dbFactory, TimeProvider time)
{
    public async Task CaptureAsync(string title)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        db.Tasks.Add(new TaskItem(title, time.UtcDateTime()));
        await db.SaveChangesAsync();
    }

    public async Task<List<TaskItem>> ListAsync(TaskFilter filter)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var tasks = filter.Apply(db.Tasks.AsNoTracking().Include(t => t.Project), time.Today());
        return await filter.Sort(tasks).ToListAsync();
    }

    public async Task<DashboardCounts> CountAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var due = new Dictionary<DueBucket, int>();
        foreach (var bucket in Enum.GetValues<DueBucket>())
        {
            due[bucket] = await TaskFilter.DueIn(bucket).Apply(db.Tasks, time.Today()).CountAsync();
        }

        var byState = await db.Tasks.GroupBy(t => t.State)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        return new DashboardCounts(due, byState);
    }

    public Task UpdateAsync(int id, TaskEdit edit) => ChangeAsync(id, async (db, task) =>
    {
        task.Rename(edit.Title);
        task.Memo = string.IsNullOrWhiteSpace(edit.Memo) ? null : edit.Memo.Trim();
        task.DueDate = edit.DueDate;
        // 編集中に削除されたプロジェクトは見つからず、「プロジェクトなし」になる。
        task.AssignTo(edit.ProjectId is null ? null : await db.Projects.FindAsync(edit.ProjectId));
        task.MoveTo(edit.State, time.UtcDateTime());
        task.SetWaitingFor(edit.WaitingFor);
    });

    public Task MoveAsync(int id, TaskState state) => ChangeAsync(id, (_, task) =>
    {
        task.MoveTo(state, time.UtcDateTime());
        return Task.CompletedTask;
    });

    public Task ReopenAsync(int id) => ChangeAsync(id, (_, task) =>
    {
        task.Reopen();
        return Task.CompletedTask;
    });

    public async Task DeleteAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.Tasks.Where(t => t.Id == id).ExecuteDeleteAsync();
    }

    private async Task ChangeAsync(int id, Func<GtdDbContext, TaskItem, Task> change)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        // TaskItem が所属プロジェクトの状態も変えるため、一緒に読み込む。
        if (await db.Tasks.Include(t => t.Project).FirstOrDefaultAsync(t => t.Id == id) is { } task)
        {
            await change(db, task);
            await db.SaveChangesAsync();
        }
    }
}
