namespace FocusFlow.DAL.Persistence.Configurations.Teams;

public class TeamInvitationConfiguration : IEntityTypeConfiguration<TeamInvitation>
{
    public void Configure(EntityTypeBuilder<TeamInvitation> builder)
    {
        builder.ToTable("TeamInvitations", table =>
        {
            table.HasCheckConstraint("CK_TeamInvitations_Source", "[Source] IN ('Search','Link')");
            table.HasCheckConstraint("CK_TeamInvitations_Status", "[Status] IN ('Pending','Accepted','Rejected')");
        });
        builder.HasKey(i => i.InvitationId);
        builder.Property(i => i.Source).HasConversion<string>().HasMaxLength(6).IsRequired();
        builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(8).HasDefaultValueSql("'Pending'").IsRequired();
        builder.Property(i => i.RequestedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(i => i.RespondedAt).HasColumnType("datetime2");
        builder.HasOne(i => i.Team).WithMany(t => t.Invitations).HasForeignKey(i => i.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(i => i.User).WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(i => new { i.TeamId, i.UserId }).HasDatabaseName("UX_TeamInvitations_Pending").IsUnique().HasFilter("[Status] = 'Pending'");
    }
}
