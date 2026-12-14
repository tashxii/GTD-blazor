namespace GTD.Projects;

/// <summary>終わりのある取り組み。未完了のタスクがある間は完了にできない(<see cref="ProjectService.CompleteAsync"/>)。</summary>
public class Project
{
    private Project() { }

    public Project(string name, DateTime utcNow)
    {
        Rename(name);
        CreatedAt = utcNow;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public DateTime CreatedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public void Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
    }

    public void Complete(DateTime utcNow) => CompletedAt ??= utcNow;

    public void Reopen() => CompletedAt = null;
}
