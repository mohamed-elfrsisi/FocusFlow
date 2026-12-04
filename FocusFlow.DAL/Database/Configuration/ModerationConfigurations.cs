namespace FocusFlow.DAL.Data.Configuration;

public class ModerationCaseConfiguration : IEntityTypeConfiguration<ModerationCase>
{
    public void Configure(EntityTypeBuilder<ModerationCase> builder)
    {
        builder.ToTable("ModerationCases", table => table.HasCheckConstraint(
            "CK_ModerationCases_Status",
            "[Status] IN ('Open','UnderReview','Resolved','Dismissed','Escalated')"));
        builder.HasKey(c => c.ModerationCaseId);
        builder.Property(c => c.UserId).HasMaxLength(450).IsRequired();
        builder.Property(c => c.Summary).HasMaxLength(2000).IsRequired();
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(16).HasDefaultValueSql("'Open'").IsRequired();
        builder.Property(c => c.OpenedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(c => c.ClosedAt).HasColumnType("datetime2");

        builder.HasOne(c => c.User).WithMany(u => u.ModerationCases)
            .HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(c => c.Team).WithMany()
            .HasForeignKey(c => c.TeamId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(c => c.Report).WithMany()
            .HasForeignKey(c => c.ReportId).OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(c => c.UserId).HasDatabaseName("IX_ModerationCases_User");
        builder.HasIndex(c => c.Status).HasDatabaseName("IX_ModerationCases_Status");
    }
}

public class UserWarningConfiguration : IEntityTypeConfiguration<UserWarning>
{
    public void Configure(EntityTypeBuilder<UserWarning> builder)
    {
        builder.ToTable("UserWarnings", table => table.HasCheckConstraint(
            "CK_UserWarnings_Status", "[Status] IN ('Active','Cancelled','Reversed')"));
        builder.HasKey(w => w.UserWarningId);
        builder.Property(w => w.UserId).HasMaxLength(450).IsRequired();
        builder.Property(w => w.IssuedByUserId).HasMaxLength(450).IsRequired();
        builder.Property(w => w.ViolationType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(w => w.Reason).HasMaxLength(2000).IsRequired();
        builder.Property(w => w.EvidenceReference).HasMaxLength(500);
        builder.Property(w => w.Status).HasConversion<string>().HasMaxLength(16).HasDefaultValueSql("'Active'").IsRequired();
        builder.Property(w => w.CancellationReason).HasMaxLength(2000);
        builder.Property(w => w.IssuedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(w => w.CancelledAt).HasColumnType("datetime2");

        builder.HasOne(w => w.User).WithMany(u => u.Warnings)
            .HasForeignKey(w => w.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(w => w.ModerationCase).WithMany(c => c.Warnings)
            .HasForeignKey(w => w.ModerationCaseId).OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(w => w.UserId).HasDatabaseName("IX_UserWarnings_User");
        builder.HasIndex(w => w.Status).HasDatabaseName("IX_UserWarnings_Status");
        builder.HasIndex(w => w.ModerationCaseId).HasDatabaseName("IX_UserWarnings_Case");
    }
}

public class UserRestrictionConfiguration : IEntityTypeConfiguration<UserRestriction>
{
    public void Configure(EntityTypeBuilder<UserRestriction> builder)
    {
        builder.ToTable("UserRestrictions", table => table.HasCheckConstraint(
            "CK_UserRestrictions_Type", "[Type] IN ('Suspension','Ban')"));
        builder.HasKey(r => r.UserRestrictionId);
        builder.Property(r => r.UserId).HasMaxLength(450).IsRequired();
        builder.Property(r => r.IssuedByUserId).HasMaxLength(450).IsRequired();
        builder.Property(r => r.RevokedByUserId).HasMaxLength(450);
        builder.Property(r => r.Type).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(r => r.Reason).HasMaxLength(2000).IsRequired();
        builder.Property(r => r.IssuedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(r => r.ExpiresAt).HasColumnType("datetime2");
        builder.Property(r => r.RevokedAt).HasColumnType("datetime2");

        builder.HasOne(r => r.User).WithMany(u => u.Restrictions)
            .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(r => r.Report).WithMany()
            .HasForeignKey(r => r.ReportId).OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(r => r.UserId).HasDatabaseName("IX_UserRestrictions_User");
        builder.HasIndex(r => new { r.Type, r.IsActive }).HasDatabaseName("IX_UserRestrictions_TypeActive");
    }
}

public class ModerationAppealConfiguration : IEntityTypeConfiguration<ModerationAppeal>
{
    public void Configure(EntityTypeBuilder<ModerationAppeal> builder)
    {
        builder.ToTable("ModerationAppeals", table => table.HasCheckConstraint(
            "CK_ModerationAppeals_Status", "[Status] IN ('Pending','UnderReview','Approved','Rejected')"));
        builder.HasKey(a => a.ModerationAppealId);
        builder.Property(a => a.UserId).HasMaxLength(450).IsRequired();
        builder.Property(a => a.ReviewedByUserId).HasMaxLength(450);
        builder.Property(a => a.Reason).HasMaxLength(2000).IsRequired();
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(16).HasDefaultValueSql("'Pending'").IsRequired();
        builder.Property(a => a.DecisionReason).HasMaxLength(2000);
        builder.Property(a => a.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(a => a.ReviewedAt).HasColumnType("datetime2");

        builder.HasOne(a => a.User).WithMany(u => u.Appeals)
            .HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(a => a.Warning).WithMany(w => w.Appeals)
            .HasForeignKey(a => a.UserWarningId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(a => a.Restriction).WithMany(r => r.Appeals)
            .HasForeignKey(a => a.UserRestrictionId).OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(a => a.Status).HasDatabaseName("IX_ModerationAppeals_Status");
        builder.HasIndex(a => a.UserId).HasDatabaseName("IX_ModerationAppeals_User");
    }
}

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
