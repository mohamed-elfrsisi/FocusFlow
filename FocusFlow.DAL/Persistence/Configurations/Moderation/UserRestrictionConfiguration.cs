namespace FocusFlow.DAL.Persistence.Configurations.Moderation;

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
