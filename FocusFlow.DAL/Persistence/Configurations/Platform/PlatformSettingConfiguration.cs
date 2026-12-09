using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FocusFlow.DAL.Persistence.Configurations.Platform;

public class PlatformSettingConfiguration : IEntityTypeConfiguration<PlatformSetting>
{
    public void Configure(EntityTypeBuilder<PlatformSetting> builder)
    {
        builder.ToTable("PlatformSettings");
        builder.HasKey(s => s.PlatformSettingId);
        builder.Property(s => s.Key).HasMaxLength(100).IsRequired();
        builder.Property(s => s.Value).HasMaxLength(500).IsRequired();
        builder.Property(s => s.UpdatedByUserId).HasMaxLength(450);
        builder.HasIndex(s => s.Key).IsUnique();
    }
}
