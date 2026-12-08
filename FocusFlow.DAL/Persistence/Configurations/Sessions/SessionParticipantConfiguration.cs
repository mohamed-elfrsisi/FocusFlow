namespace FocusFlow.DAL.Persistence.Configurations.Sessions;

public class SessionParticipantConfiguration : IEntityTypeConfiguration<SessionParticipant>
{
    public void Configure(EntityTypeBuilder<SessionParticipant> builder)
    {
        builder.ToTable("SessionParticipants");
        builder.HasKey(p => p.ParticipantId);
        builder.Property(p => p.JoinedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(p => p.LeftAt).HasColumnType("datetime2");
        builder.Property(p => p.TasksCompleted).HasDefaultValue(0);
        builder.HasOne(p => p.Session).WithMany(s => s.Participants).HasForeignKey(p => p.SessionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(p => p.User).WithMany(u => u.SessionParticipations).HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasAlternateKey(p => new { p.SessionId, p.UserId }).HasName("UQ_SessionParticipants");
    }
}
