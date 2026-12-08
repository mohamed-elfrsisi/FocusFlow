namespace FocusFlow.DAL.Persistence.Configurations.Teams;

public class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("TeamMembers", table => table.HasCheckConstraint("CK_TeamMembers_Role", "[Role] IN ('Owner','Member')"));
        builder.HasKey(m => m.TeamMemberId);
        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(6).IsRequired();
        builder.Property(m => m.JoinedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(m => m.TotalCompleted).HasDefaultValue(0);
        builder.Property(m => m.MutedUntil).HasColumnType("datetime2");
        builder.HasOne(m => m.Team).WithMany(t => t.Members).HasForeignKey(m => m.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(m => m.User).WithMany(u => u.TeamMemberships).HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasAlternateKey(m => new { m.TeamId, m.UserId }).HasName("UQ_TeamMembers");
        builder.HasIndex(m => m.UserId).HasDatabaseName("IX_TeamMembers_User");
    }
}
