namespace FocusFlow.DAL.Persistence.Configurations.Accounts;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", table => table.HasCheckConstraint("CK_Users_Role", "[Role] IN ('User','Admin')"));
        builder.HasKey(u => u.UserId);
        builder.Property(u => u.UserId).HasMaxLength(450).ValueGeneratedNever();
        builder.Property(u => u.FullName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(u => u.EmailVerified).HasDefaultValue(false);
        builder.Property(u => u.EmailVerifiedAt).HasColumnType("datetime2");
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(10).HasDefaultValueSql("'User'").IsRequired();
        builder.Property(u => u.IsActive).HasDefaultValue(true);
        builder.Property(u => u.LastLoginAt).HasColumnType("datetime2");
        builder.Property(u => u.LastActiveAt).HasColumnType("datetime2");
        builder.Property(u => u.ProfileImage).HasMaxLength(500);
        builder.Property(u => u.CoverImage).HasMaxLength(500);
        builder.Property(u => u.Bio).HasMaxLength(190);
        builder.Property(u => u.EmailNotificationsEnabled).HasDefaultValue(true);
        builder.Property(u => u.Nickname).HasMaxLength(32);
        builder.Property(u => u.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(u => u.Email).IsUnique().HasDatabaseName("UX_Users_Email");
        // builder.HasAlternateKey(u => u.Email).HasName("UQ_Users_Email");
        builder.HasIndex(u => u.Role).HasDatabaseName("IX_Users_Role");
        builder.HasIndex(u => u.IsActive).HasDatabaseName("IX_Users_IsActive");
        builder.HasIndex(u => u.Nickname).IsUnique().HasFilter("[Nickname] IS NOT NULL").HasDatabaseName("UX_Users_Nickname");
    }
}
