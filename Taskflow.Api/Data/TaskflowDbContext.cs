using Microsoft.EntityFrameworkCore;
using Taskflow.Api.Models;

namespace Taskflow.Api.Data;

public class TaskflowDbContext : DbContext
{
    public TaskflowDbContext(DbContextOptions<TaskflowDbContext> options) : base(options)
    {
    }

    public DbSet<Project> Projects { get; set; } = null!;

    public DbSet<TaskItem> TaskItems { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Project>()
            .HasMany(p => p.TaskItems)
            .WithOne(t => t.Project)
            .HasForeignKey(t => t.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Project>(project =>
        {
            project.Property(p => p.Name).HasMaxLength(Project.NameMaxLength);
            project.Property(p => p.Description).HasMaxLength(Project.DescriptionMaxLength);
            project.Property(p => p.Status).HasConversion<string>();
            project.ToTable(t => t.HasCheckConstraint("CK_Projects_Status", StatusIn<ProjectStatus>()));
        });

        modelBuilder.Entity<TaskItem>(taskItem =>
        {
            taskItem.Property(t => t.Title).HasMaxLength(TaskItem.TitleMaxLength);
            taskItem.Property(t => t.Description).HasMaxLength(TaskItem.DescriptionMaxLength);
            taskItem.Property(t => t.Status).HasConversion<string>();
            taskItem.ToTable(t => t.HasCheckConstraint("CK_TaskItems_Status", StatusIn<TaskItemStatus>()));
        });
    }

    // Built from the enum, so a new status needs a migration before the tests pass.
    private static string StatusIn<TEnum>() where TEnum : struct, Enum =>
        $"\"Status\" IN ({string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"))})";
}
