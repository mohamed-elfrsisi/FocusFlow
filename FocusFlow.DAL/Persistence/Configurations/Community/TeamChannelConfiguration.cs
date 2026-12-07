namespace FocusFlow.DAL.Persistence.Configurations.Community;

public class TeamChannelConfiguration : IEntityTypeConfiguration<TeamChannel>
{
    public void Configure(EntityTypeBuilder<TeamChannel> builder)
    {
        builder.ToTable("TeamChannels", table => table.HasCheckConstraint("CK_TeamChannels_Type", "[Type] IN ('Text','Voice')"));
        builder.HasKey(c => c.ChannelId);
        builder.Property(c => c.Name).HasMaxLength(60).IsRequired();
        builder.Property(c => c.Topic).HasMaxLength(250);
        builder.Property(c => c.Type).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(c => c.Position).HasDefaultValue(0);
        builder.Property(c => c.CreatedById).HasMaxLength(450).IsRequired();
        builder.Property(c => c.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne(c => c.Team).WithMany(t => t.Channels).HasForeignKey(c => c.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(c => c.Category).WithMany(c => c.Channels).HasForeignKey(c => c.CategoryId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(c => new { c.TeamId, c.CategoryId, c.Position }).HasDatabaseName("IX_TeamChannels_Team_Category_Position");
    }
}
