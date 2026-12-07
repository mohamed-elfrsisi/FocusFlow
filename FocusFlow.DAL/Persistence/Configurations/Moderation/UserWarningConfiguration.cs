namespace FocusFlow.DAL.Persistence.Configurations.Moderation;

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
