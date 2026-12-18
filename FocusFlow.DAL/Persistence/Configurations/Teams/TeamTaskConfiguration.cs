namespace FocusFlow.DAL.Persistence.Configurations.Teams;

public class TeamTaskConfiguration : IEntityTypeConfiguration<TeamTask>
{
    public void Configure(EntityTypeBuilder<TeamTask> builder)
    {
        builder.ToTable("TeamTasks", table =>
        {
            table.HasCheckConstraint("CK_TeamTasks_Priority", "[Priority] IN ('High','Medium','Low')");
            table.HasCheckConstraint("CK_TeamTasks_MemberPriority", "[MemberPriority] IS NULL OR [MemberPriority] IN ('High','Medium','Low')");
            table.HasCheckConstraint("CK_TeamTasks_AssignmentStatus", "[AssignmentStatus] IS NULL OR [AssignmentStatus] IN ('Pending','Accepted','Rejected')");
        });
        builder.HasKey(t => t.TeamTaskId);
        builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Priority).HasConversion<string>().HasMaxLength(6).IsRequired();
        builder.Property(t => t.MemberPriority).HasConversion<string>().HasMaxLength(6);
        builder.Property(t => t.AssignmentStatus).HasConversion<string>().HasMaxLength(8);
        builder.Property(t => t.IsDone).HasDefaultValue(false);
        builder.Property(t => t.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(t => t.CompletedAt).HasColumnType("datetime2");
        builder.Property(t => t.AssignedAt).HasColumnType("datetime2");
        builder.Property(t => t.RespondedAt).HasColumnType("datetime2");
        builder.HasOne(t => t.Team).WithMany(t => t.Tasks).HasForeignKey(t => t.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(t => t.AssignedTo).WithMany().HasForeignKey(t => t.AssignedToUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(t => t.AssignedBy).WithMany().HasForeignKey(t => t.AssignedByUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(t => t.AssignedToUserId).HasDatabaseName("IX_TeamTasks_AssignedTo");
    }
}
