namespace FocusFlow.DAL.Persistence.Configurations.Accounts;

public class ExternalLoginConfiguration : IEntityTypeConfiguration<ExternalLogin>
{
    public void Configure(EntityTypeBuilder<ExternalLogin> builder)
    {
        builder.ToTable("ExternalLogins");
        builder.HasKey(l => l.ExternalLoginId);
        builder.Property(l => l.Provider).HasMaxLength(32).IsRequired();
        builder.Property(l => l.ProviderKey).HasMaxLength(256).IsRequired();
        builder.Property(l => l.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(l => new { l.Provider, l.ProviderKey }).IsUnique().HasDatabaseName("UQ_ExternalLogins_Provider_Key");
        builder.HasOne(l => l.User).WithMany(u => u.ExternalLogins).HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
