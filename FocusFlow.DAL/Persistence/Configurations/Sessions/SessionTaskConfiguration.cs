namespace FocusFlow.DAL.Persistence.Configurations.Sessions;

public class SessionTaskConfiguration : IEntityTypeConfiguration<SessionTask>
{
    public void Configure(EntityTypeBuilder<SessionTask> builder)
    {
        builder.ToTable("SessionTasks");
        builder.HasKey(st => new { st.ParticipantId, st.TaskId });
        builder.Property(st => st.IsChecked).HasDefaultValue(false);
        builder.Property(st => st.CheckedAt).HasColumnType("datetime2");
        builder.HasOne(st => st.Participant).WithMany(p => p.SessionTasks).HasForeignKey(st => st.ParticipantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(st => st.Task).WithMany().HasForeignKey(st => st.TaskId).OnDelete(DeleteBehavior.NoAction);
    }
}
