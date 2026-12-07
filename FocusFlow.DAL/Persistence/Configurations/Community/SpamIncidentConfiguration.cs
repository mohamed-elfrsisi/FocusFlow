namespace FocusFlow.DAL.Persistence.Configurations.Community;

public class SpamIncidentConfiguration : IEntityTypeConfiguration<SpamIncident>
{
    public void Configure(EntityTypeBuilder<SpamIncident> builder)
    {
        builder.ToTable("SpamIncidents");
        builder.HasKey(i => i.IncidentId);
        builder.Property(i => i.UserId).HasMaxLength(450).IsRequired();
        builder.Property(i => i.Reason).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(i => i.Action).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(i => i.ContentSample).HasMaxLength(200).IsRequired();
        builder.Property(i => i.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne(i => i.Team).WithMany().HasForeignKey(i => i.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(i => i.User).WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(i => new { i.TeamId, i.CreatedAt }).HasDatabaseName("IX_SpamIncidents_Team_Created");
        builder.HasIndex(i => new { i.UserId, i.TeamId, i.CreatedAt }).HasDatabaseName("IX_SpamIncidents_User_Team_Created");
    }
}
