namespace FocusFlow.DAL.Persistence.Configurations.Moderation;

public class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.ToTable("Reports", table => table.HasCheckConstraint(
            "CK_Reports_Status",
            "[Status] IN ('Pending','UnderReview','Resolved','Dismissed','Escalated','Open')"));
        builder.HasKey(r => r.ReportId);
        builder.Property(r => r.ReporterId).HasMaxLength(450).IsRequired();
        builder.Property(r => r.ReportedUserId).HasMaxLength(450);
        builder.Property(r => r.ReviewedByUserId).HasMaxLength(450);
        builder.Property(r => r.ResolvedByUserId).HasMaxLength(450);
        builder.Property(r => r.TargetType).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(r => r.Reason).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Details).HasMaxLength(2000);
        builder.Property(r => r.AdminDecision).HasMaxLength(64);
        builder.Property(r => r.AdminReason).HasMaxLength(2000);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(16).HasDefaultValueSql("'Pending'").IsRequired();
        builder.Property(r => r.ResolutionNote).HasMaxLength(2000);
        builder.Property(r => r.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(r => r.ReviewedAt).HasColumnType("datetime2");
        builder.Property(r => r.ResolvedAt).HasColumnType("datetime2");

        builder.HasOne(r => r.Reporter).WithMany(u => u.SubmittedReports)
            .HasForeignKey(r => r.ReporterId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(r => r.ReportedUser).WithMany(u => u.ReportedIn)
            .HasForeignKey(r => r.ReportedUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(r => r.Team).WithMany(t => t.Reports)
            .HasForeignKey(r => r.TeamId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(r => r.Message).WithMany()
            .HasForeignKey(r => r.MessageId).OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(r => r.Status).HasDatabaseName("IX_Reports_Status");
        builder.HasIndex(r => r.CreatedAt).HasDatabaseName("IX_Reports_CreatedAt");
        builder.HasIndex(r => new { r.TargetType, r.TargetId }).HasDatabaseName("IX_Reports_Target");
        builder.HasIndex(r => r.ReportedUserId).HasDatabaseName("IX_Reports_ReportedUser");
        builder.HasIndex(r => r.TeamId).HasDatabaseName("IX_Reports_Team");
    }
}
