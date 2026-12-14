using GTD.Projects;
using GTD.Reviews;
using GTD.Tasks;
using Microsoft.EntityFrameworkCore;

namespace GTD.Data;

public class GtdDbContext(DbContextOptions<GtdDbContext> options) : DbContext(options)
{
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskItem>().HasIndex(t => t.State);
        modelBuilder.Entity<TaskItem>().HasOne(t => t.Project).WithMany()
            .HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.SetNull);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<TaskState>().HaveConversion<string>();
    }
}
