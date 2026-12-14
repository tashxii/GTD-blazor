namespace GTD.Tasks;

public enum TaskState
{
    Inbox,
    Next,
    Waiting,
    Someday,
    Done,
}

public static class TaskStateExtensions
{
    public static string Label(this TaskState state) => state switch
    {
        TaskState.Inbox => "Inbox",
        TaskState.Next => "次にやること",
        TaskState.Waiting => "連絡待ち",
        TaskState.Someday => "いつかやる",
        TaskState.Done => "完了",
        _ => throw new ArgumentOutOfRangeException(nameof(state)),
    };
}
