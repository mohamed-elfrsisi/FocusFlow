namespace FocusFlow.DAL.Persistence.Configurations.Community;

public class ChannelCategoryConfiguration : IEntityTypeConfiguration<ChannelCategory>
{
    public void Configure(EntityTypeBuilder<ChannelCategory> builder)
    {
        builder.ToTable("ChannelCategories");
        builder.HasKey(c => c.CategoryId);
        builder.Property(c => c.Name).HasMaxLength(60).IsRequired();
        builder.Property(c => c.Position).HasDefaultValue(0);
        builder.Property(c => c.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne(c => c.Team).WithMany(t => t.ChannelCategories).HasForeignKey(c => c.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(c => new { c.TeamId, c.Position }).HasDatabaseName("IX_ChannelCategories_Team_Position");
    }
}
