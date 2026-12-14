using System.Linq.Expressions;
using GTD.Data;
using GTD.Tasks;
using Microsoft.EntityFrameworkCore;

namespace GTD.Projects;

/// <param name="OpenCount">未完了のタスク数(次にやることを含む)。</param>
public record ProjectSummary(int Id, string Name, DateTime? CompletedAt, int OpenCount, int NextCount)
{
    /// <summary>進行中なのに、次にやることが1つもない。</summary>
    public bool IsStalled => CompletedAt is null && NextCount == 0;
}

public class ProjectService(IDbContextFactory<GtdDbContext> dbFactory, TimeProvider time)
{
    public async Task<List<ProjectSummary>> ListAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Projects.OrderBy(p => p.CreatedAt).ThenBy(p => p.Id).Select(Summary(db)).ToListAsync();
    }

    public async Task<ProjectSummary?> FindAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Projects.Where(p => p.Id == id).Select(Summary(db)).FirstOrDefaultAsync();
    }

    public async Task CreateAsync(string name)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        db.Projects.Add(new Project(name, time.UtcDateTime()));
        await db.SaveChangesAsync();
    }

    public Task RenameAsync(int id, string name) => ChangeAsync(id, project => project.Rename(name));

    public Task ReopenAsync(int id) => ChangeAsync(id, project => project.Reopen());

    /// <summary>未完了のタスクが残っている場合は何もせず false を返す。</summary>
    public async Task<bool> CompleteAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        if (await db.Projects.FindAsync(id) is not { } project
            || await db.Tasks.AnyAsync(t => t.ProjectId == id && t.State != TaskState.Done))
        {
            return false;
        }

        project.Complete(time.UtcDateTime());
        await db.SaveChangesAsync();
        return true;
    }

    /// <summary>タスクは残り、「プロジェクトなし」になる(外部キーの SET NULL)。</summary>
    public async Task DeleteAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.Projects.Where(p => p.Id == id).ExecuteDeleteAsync();
    }

    private async Task ChangeAsync(int id, Action<Project> change)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        if (await db.Projects.FindAsync(id) is { } project)
        {
            change(project);
            await db.SaveChangesAsync();
        }
    }

    private static Expression<Func<Project, ProjectSummary>> Summary(GtdDbContext db) => p => new ProjectSummary(
        p.Id, p.Name, p.CompletedAt,
        db.Tasks.Count(t => t.ProjectId == p.Id && t.State != TaskState.Done),
        db.Tasks.Count(t => t.ProjectId == p.Id && t.State == TaskState.Next));
}
