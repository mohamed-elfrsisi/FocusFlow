namespace FocusFlow.DAL.Persistence.Configurations.Sessions;

public class FocusSessionConfiguration : IEntityTypeConfiguration<FocusSession>
{
    public void Configure(EntityTypeBuilder<FocusSession> builder)
    {
        builder.ToTable("FocusSessions", table =>
        {
            table.HasCheckConstraint("CK_FocusSessions_TimerMode", "[TimerMode] IN ('Pomodoro','Normal')");
            table.HasCheckConstraint("CK_FocusSessions_Status", "[Status] IN ('Active','Closed')");
            table.HasCheckConstraint("CK_FocusSessions_CurrentPhase", "[CurrentPhase] IN ('Focus','Break','LongBreak')");
        });
        builder.HasKey(s => s.SessionId);
        builder.Property(s => s.TimerMode).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(s => s.FocusMinutes).HasDefaultValue(25);
        builder.Property(s => s.BreakMinutes).HasDefaultValue(5);
        builder.Property(s => s.LongBreakMinutes).HasDefaultValue(15);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(10).HasDefaultValueSql("'Active'").IsRequired();
        builder.Property(s => s.CurrentPhase).HasConversion<string>().HasMaxLength(10).HasDefaultValueSql("'Focus'").IsRequired();
        builder.Property(s => s.PhaseStartedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(s => s.CompletedFocusCycles).HasDefaultValue(0);
        builder.Property(s => s.IsPaused).HasDefaultValue(false);
        builder.Property(s => s.PausedElapsedSeconds).HasDefaultValue(0);
        builder.Property(s => s.StartedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(s => s.EndedAt).HasColumnType("datetime2");
        builder.Property(s => s.LastTimerAction).HasMaxLength(20);
        builder.Property(s => s.LastTimerActionAt).HasColumnType("datetime2");
        builder.HasOne(s => s.StartedByUser).WithMany(u => u.StartedSessions).HasForeignKey(s => s.StartedBy).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(s => s.HostUser).WithMany().HasForeignKey(s => s.HostUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(s => s.LastTimerActionByUser).WithMany().HasForeignKey(s => s.LastTimerActionByUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(s => s.Team).WithMany(t => t.Sessions).HasForeignKey(s => s.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(s => s.TeamId).HasDatabaseName("UX_FocusSessions_OneActivePerTeam").IsUnique().HasFilter("[Status] = 'Active' AND [TeamId] IS NOT NULL");
    }
}
