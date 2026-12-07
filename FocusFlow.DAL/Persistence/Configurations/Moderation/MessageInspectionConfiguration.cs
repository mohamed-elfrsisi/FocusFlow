namespace FocusFlow.DAL.Persistence.Configurations.Moderation;

public class MessageInspectionConfiguration : IEntityTypeConfiguration<MessageInspection>
{
    public void Configure(EntityTypeBuilder<MessageInspection> builder)
    {
        builder.ToTable("MessageInspections");
        builder.HasKey(i => i.MessageInspectionId);
        builder.Property(i => i.AdminUserId).HasMaxLength(450).IsRequired();
        builder.Property(i => i.ReviewReason).HasMaxLength(500).IsRequired();
        builder.Property(i => i.AccessedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(i => i.ReportId).HasDatabaseName("IX_MessageInspections_Report");
        builder.HasIndex(i => i.AdminUserId).HasDatabaseName("IX_MessageInspections_Admin");
        builder.HasIndex(i => i.AccessedAt).HasDatabaseName("IX_MessageInspections_AccessedAt");
    }
}
