using System.ComponentModel.DataAnnotations;

namespace GTD.Tasks;

/// <summary>編集フォームの入力値。</summary>
public class TaskEdit
{
    [Required(ErrorMessage = "タイトルを入力してください")]
    public string Title { get; set; } = "";
    public string? Memo { get; set; }
    public DateOnly? DueDate { get; set; }
    public TaskState State { get; set; }
    public string? WaitingFor { get; set; }
    public int? ProjectId { get; set; }

    public static TaskEdit From(TaskItem task) => new()
    {
        Title = task.Title,
        Memo = task.Memo,
        DueDate = task.DueDate,
        State = task.State,
        WaitingFor = task.WaitingFor,
        ProjectId = task.ProjectId,
    };
}
