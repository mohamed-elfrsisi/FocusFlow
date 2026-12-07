namespace FocusFlow.DAL.Persistence.Configurations.Moderation;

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
