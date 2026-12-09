namespace FocusFlow.DAL.Persistence.Configurations.Accounts;

public class UserTokenConfiguration : IEntityTypeConfiguration<UserToken>
{
    public void Configure(EntityTypeBuilder<UserToken> builder)
    {
        builder.ToTable("UserTokens", table => table.HasCheckConstraint("CK_UserTokens_TokenType", "[TokenType] IN ('Verify','Reset')"));
        builder.HasKey(t => t.TokenId);
        builder.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
        builder.Property(t => t.TokenType).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(t => t.ExpiresAt).HasColumnType("datetime2");
        builder.Property(t => t.IsUsed).HasDefaultValue(false);
        builder.HasOne(t => t.User).WithMany(u => u.Tokens).HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(t => t.TokenHash).HasDatabaseName("IX_UserTokens_Hash");
    }
}
