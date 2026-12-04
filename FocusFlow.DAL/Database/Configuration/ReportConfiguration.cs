namespace FocusFlow.DAL.Data.Configuration;

public class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.ToTable("Reports", table => table.HasCheckConstraint("CK_Reports_Status", "[Status] IN ('Open','Resolved','Dismissed')"));
        builder.HasKey(r => r.ReportId);
        builder.Property(r => r.ReporterId).HasMaxLength(450).IsRequired();
        builder.Property(r => r.ResolvedByUserId).HasMaxLength(450);
        builder.Property(r => r.TargetType).HasMaxLength(32).IsRequired();
        builder.Property(r => r.Reason).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Details).HasMaxLength(2000);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(16).HasDefaultValueSql("'Open'").IsRequired();
        builder.Property(r => r.ResolutionNote).HasMaxLength(2000);
        builder.Property(r => r.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(r => r.ResolvedAt).HasColumnType("datetime2");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_Reports_Status");
        builder.HasIndex(r => r.CreatedAt).HasDatabaseName("IX_Reports_CreatedAt");
        builder.HasIndex(r => new { r.TargetType, r.TargetId }).HasDatabaseName("IX_Reports_Target");
    }
}
