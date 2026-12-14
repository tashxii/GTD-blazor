using GTD.Projects;

namespace GTD.Tasks;

/// <summary>タスク。状態の移り変わりのルールはここに集約する。</summary>
public class TaskItem
{
    private TaskItem() { }

    public TaskItem(string title, DateTime utcNow)
    {
        Rename(title);
        CreatedAt = utcNow;
    }

    public int Id { get; private set; }
    public string Title { get; private set; } = "";
    public string? Memo { get; set; }

    /// <summary>過ぎると本当に困る日。「その日にやりたい」という希望日ではない。</summary>
    public DateOnly? DueDate { get; set; }

    public TaskState State { get; private set; } = TaskState.Inbox;

    /// <summary>完了を取り消したときに戻る状態。完了中だけ値を持つ。</summary>
    public TaskState? StateBeforeDone { get; private set; }

    public int? ProjectId { get; private set; }
    public Project? Project { get; private set; }

    public string? WaitingFor { get; private set; }
    public DateTime? WaitingSince { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public void Rename(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Title = title.Trim();
    }

    public void MoveTo(TaskState state, DateTime utcNow)
    {
        if (state == State)
        {
            return;
        }

        if (state == TaskState.Done)
        {
            // 連絡待ちの情報は、完了を取り消したときのために残しておく。
            StateBeforeDone = State;
            CompletedAt = utcNow;
            State = TaskState.Done;
            return;
        }

        if (State == TaskState.Done)
        {
            Reopen();
            MoveTo(state, utcNow);
            return;
        }

        State = state;
        WaitingFor = null;
        WaitingSince = state == TaskState.Waiting ? utcNow : null;
    }

    /// <summary>完了を取り消し、完了する前の状態に戻す。</summary>
    public void Reopen()
    {
        if (State != TaskState.Done)
        {
            return;
        }

        State = StateBeforeDone ?? TaskState.Inbox;
        StateBeforeDone = null;
        CompletedAt = null;
        ReopenProject();
    }

    public void AssignTo(Project? project)
    {
        Project = project;
        ProjectId = project?.Id;
        ReopenProject();
    }

    /// <summary>未完了のタスクを持つプロジェクトは、完了のままにしない。</summary>
    private void ReopenProject()
    {
        if (State != TaskState.Done)
        {
            Project?.Reopen();
        }
    }

    public void SetWaitingFor(string? person)
    {
        if (State == TaskState.Waiting)
        {
            WaitingFor = string.IsNullOrWhiteSpace(person) ? null : person.Trim();
        }
    }
}
