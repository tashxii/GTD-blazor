using GTD.Data;
using GTD.Projects;
using GTD.Reviews;
using GTD.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GTD.Tests;

/// <summary>メモリ上の SQLite と、操作できる時計を使うテストの土台。現在時刻は日本時間の 2026/12/14 12:00 から始まる。</summary>
public abstract class TestDatabase : IDisposable
{
    protected static readonly DateOnly Today = new(2026, 12, 14);

    private readonly SqliteConnection connection = new("Data Source=:memory:");

    protected TestDatabase()
    {
        connection.Open();
        var factory = new Factory(new DbContextOptionsBuilder<GtdDbContext>().UseSqlite(connection).Options);
        using var db = factory.CreateDbContext();
        db.Database.Migrate();
        Tasks = new TaskService(factory, Time);
        Projects = new ProjectService(factory, Time);
        Reviews = new ReviewService(factory, Time);
    }

    protected FakeTime Time { get; } = new();
    protected TaskService Tasks { get; }
    protected ProjectService Projects { get; }
    protected ReviewService Reviews { get; }

    public void Dispose()
    {
        connection.Dispose();
        GC.SuppressFinalize(this);
    }

    protected async Task<int> AddAsync(
        string title, TaskState state = TaskState.Inbox, DateOnly? due = null, int? projectId = null)
    {
        await Tasks.CaptureAsync(title);
        var id = (await Tasks.ListAsync(TaskFilter.In(TaskState.Inbox))).Max(t => t.Id);
        await Tasks.UpdateAsync(id, new TaskEdit { Title = title, State = state, DueDate = due, ProjectId = projectId });
        return id;
    }

    protected async Task<int> AddProjectAsync(string name)
    {
        await Projects.CreateAsync(name);
        return (await Projects.ListAsync()).Max(p => p.Id);
    }

    protected async Task<IEnumerable<string>> TitlesAsync(TaskFilter filter) =>
        (await Tasks.ListAsync(filter)).Select(t => t.Title);

    private sealed class Factory(DbContextOptions<GtdDbContext> options) : IDbContextFactory<GtdDbContext>
    {
        public GtdDbContext CreateDbContext() => new(options);
    }

    protected sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 14, 3, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => UtcNow;

        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("JST", TimeSpan.FromHours(9), "JST", "JST");
    }
}
