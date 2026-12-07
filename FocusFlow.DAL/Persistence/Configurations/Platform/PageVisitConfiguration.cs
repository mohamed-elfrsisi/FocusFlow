namespace FocusFlow.DAL.Persistence.Configurations.Platform;

public class PageVisitConfiguration : IEntityTypeConfiguration<PageVisit>
{
    public void Configure(EntityTypeBuilder<PageVisit> builder)
    {
        builder.ToTable("PageVisits");
        builder.HasKey(v => v.PageVisitId);
        builder.Property(v => v.UserId).HasMaxLength(450);
        builder.Property(v => v.Path).HasMaxLength(300).IsRequired();
        builder.Property(v => v.IpHash).HasMaxLength(64);
        builder.Property(v => v.CountryCode).HasMaxLength(2);
        builder.Property(v => v.CountryName).HasMaxLength(100);
        builder.Property(v => v.Region).HasMaxLength(120);
        builder.Property(v => v.City).HasMaxLength(120);
        builder.Property(v => v.DeviceType).HasMaxLength(20);
        builder.Property(v => v.Browser).HasMaxLength(30);
        builder.Property(v => v.Referrer).HasMaxLength(500);
        builder.Property(v => v.VisitedAt).HasColumnType("datetime2");

        builder.HasOne(v => v.User)
            .WithMany()
            .HasForeignKey(v => v.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(v => v.VisitedAt).HasDatabaseName("IX_PageVisits_VisitedAt");
        builder.HasIndex(v => v.CountryCode).HasDatabaseName("IX_PageVisits_CountryCode");
        builder.HasIndex(v => v.UserId).HasDatabaseName("IX_PageVisits_UserId");
        builder.HasIndex(v => v.IpHash).HasDatabaseName("IX_PageVisits_IpHash");
    }
}
