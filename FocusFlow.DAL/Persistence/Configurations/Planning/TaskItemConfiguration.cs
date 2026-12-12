namespace FocusFlow.DAL.Persistence.Configurations.Planning;

public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("Tasks", table => table.HasCheckConstraint("CK_Tasks_Priority", "[Priority] IN ('High','Medium','Low')"));
        builder.HasKey(t => t.TaskId);
        builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Priority).HasConversion<string>().HasMaxLength(6).IsRequired();
        builder.Property(t => t.Quadrant).HasMaxLength(16);
        builder.Property(t => t.DueDate).HasColumnType("date");
        builder.Property(t => t.IsDone).HasDefaultValue(false);
        builder.Property(t => t.CompletedAt).HasColumnType("datetime2");
        builder.Property(t => t.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne(t => t.User).WithMany(u => u.Tasks).HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(t => new { t.UserId, t.DueDate }).HasDatabaseName("IX_Tasks_User_Due");
        builder.HasIndex(t => new { t.UserId, t.CompletedAt }).HasDatabaseName("IX_Tasks_User_Completed");
    }
}
