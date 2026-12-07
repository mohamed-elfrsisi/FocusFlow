namespace FocusFlow.DAL.Persistence.Configurations.Moderation;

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
