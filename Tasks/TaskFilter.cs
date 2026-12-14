namespace GTD.Tasks;

/// <summary>
/// 一覧に出すタスクの条件。指定した項目すべてに合うものが対象になる。
/// 静的なページから対話型の TaskList に渡すため、JSON にできる値だけを持つ。
/// </summary>
public record TaskFilter
{
    public TaskState? State { get; init; }
    public DueBucket? Due { get; init; }
    public int? ProjectId { get; init; }
    public bool NextOrWaiting { get; init; }
    public DateTime? CompletedAfter { get; init; }
    public DateTime? CompletedUntil { get; init; }

    public static TaskFilter In(TaskState state) => new() { State = state };

    public static TaskFilter DueIn(DueBucket bucket) => new() { Due = bucket };

    public static TaskFilter InProject(int projectId) => new() { ProjectId = projectId };

    /// <param name="after">この日時より後(この日時は含まない)。null なら最初から。</param>
    /// <param name="until">この日時まで(この日時を含む)。null なら現在まで。</param>
    public static TaskFilter Completed(DateTime? after, DateTime? until = null) =>
        new() { State = TaskState.Done, CompletedAfter = after, CompletedUntil = until };

    public IQueryable<TaskItem> Apply(IQueryable<TaskItem> tasks, DateOnly today)
    {
        if (State is { } state)
        {
            tasks = tasks.Where(t => t.State == state);
        }

        if (Due is { } bucket)
        {
            // Inboxやいつかやるも含め、未完了のすべてを対象にする。
            var (from, to) = bucket.Range(today);
            tasks = tasks.Where(t => t.State != TaskState.Done && t.DueDate >= from && t.DueDate <= to);
        }

        if (ProjectId is { } projectId)
        {
            tasks = tasks.Where(t => t.ProjectId == projectId);
        }

        if (NextOrWaiting)
        {
            tasks = tasks.Where(t => t.State == TaskState.Next || t.State == TaskState.Waiting);
        }

        if (CompletedAfter is { } after)
        {
            tasks = tasks.Where(t => t.CompletedAt > after);
        }

        if (CompletedUntil is { } until)
        {
            tasks = tasks.Where(t => t.CompletedAt <= until);
        }

        return tasks;
    }

    /// <summary>連絡待ちは待ち日数の長い順、ほかは締め切りの近い順。完了は末尾に新しい順。</summary>
    public IQueryable<TaskItem> Sort(IQueryable<TaskItem> tasks) => State == TaskState.Waiting
        ? tasks.OrderBy(t => t.WaitingSince).ThenBy(t => t.Id)
        : tasks.OrderBy(t => t.State == TaskState.Done).ThenByDescending(t => t.CompletedAt)
            .ThenBy(t => t.DueDate == null).ThenBy(t => t.DueDate).ThenBy(t => t.CreatedAt).ThenBy(t => t.Id);
}
