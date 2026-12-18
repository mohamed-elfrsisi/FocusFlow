namespace FocusFlow.DAL.Persistence.Configurations.Sessions;

public class SessionTaskConfiguration : IEntityTypeConfiguration<SessionTask>
{
    public void Configure(EntityTypeBuilder<SessionTask> builder)
    {
        builder.ToTable("SessionTasks", table =>
        {
            table.HasCheckConstraint("CK_SessionTasks_MemberPriority", "[MemberPriority] IS NULL OR [MemberPriority] IN ('High','Medium','Low')");
            table.HasCheckConstraint("CK_SessionTasks_AssignmentStatus", "[AssignmentStatus] IS NULL OR [AssignmentStatus] IN ('Pending','Accepted','Rejected')");
        });
        builder.HasKey(st => new { st.ParticipantId, st.TaskId });
        builder.Property(st => st.IsChecked).HasDefaultValue(false);
        builder.Property(st => st.CheckedAt).HasColumnType("datetime2");
        builder.Property(st => st.MemberPriority).HasConversion<string>().HasMaxLength(6);
        builder.Property(st => st.AssignmentStatus).HasConversion<string>().HasMaxLength(8);
        builder.Property(st => st.AssignedAt).HasColumnType("datetime2");
        builder.Property(st => st.RespondedAt).HasColumnType("datetime2");
        builder.HasOne(st => st.Participant).WithMany(p => p.SessionTasks).HasForeignKey(st => st.ParticipantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(st => st.Task).WithMany().HasForeignKey(st => st.TaskId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(st => st.AssignedBy).WithMany().HasForeignKey(st => st.AssignedByUserId).OnDelete(DeleteBehavior.NoAction);
    }
}
