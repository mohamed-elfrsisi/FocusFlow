namespace FocusFlow.DAL.Persistence.Configurations.Teams;

public class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("Teams", table =>
        {
            table.HasCheckConstraint("CK_Teams_StudyMode", "[StudyMode] IN ('Pomodoro','Normal')");
            table.HasCheckConstraint("CK_Teams_AccessMode", "[AccessMode] IN ('Open','Closed')");
        });
        builder.HasKey(t => t.TeamId);
        builder.Property(t => t.TeamName).HasMaxLength(80).IsRequired();
        builder.Property(t => t.StudyMode).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(t => t.JoinToken).HasMaxLength(64).IsRequired();
        builder.Property(t => t.AccessMode).HasConversion<string>().HasMaxLength(6).HasDefaultValueSql("'Closed'").IsRequired();
        builder.Property(t => t.IsLocked).HasDefaultValue(false);
        builder.Property(t => t.IsOwnerless).HasDefaultValue(false);
        builder.Property(t => t.LockReason).HasMaxLength(500);
        builder.Property(t => t.LockedAt).HasColumnType("datetime2");
        builder.Property(t => t.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne(t => t.Owner).WithMany(u => u.OwnedTeams).HasForeignKey(t => t.OwnerId).OnDelete(DeleteBehavior.NoAction);
        builder.HasAlternateKey(t => t.TeamName).HasName("UQ_Teams_Name");
        builder.HasAlternateKey(t => t.JoinToken).HasName("UQ_Teams_Token");
    }
}
