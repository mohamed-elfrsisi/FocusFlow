namespace FocusFlow.DAL.Persistence.Configurations.Accounts;

public class AuthEventConfiguration : IEntityTypeConfiguration<AuthEvent>
{
    public void Configure(EntityTypeBuilder<AuthEvent> builder)
    {
        builder.ToTable("AuthEvents", table => table.HasCheckConstraint("CK_AuthEvents_EventType",
            "[EventType] IN ('LoginSuccess','LoginFailed','PasswordResetRequested','PasswordResetCompleted','OAuthSuccess','OAuthFailure')"));
        builder.HasKey(a => a.AuthEventId);
        builder.Property(a => a.UserId).HasMaxLength(450);
        builder.Property(a => a.Email).HasMaxLength(256);
        builder.Property(a => a.EventType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(a => a.Provider).HasMaxLength(32);
        builder.Property(a => a.IpAddress).HasMaxLength(64);
        builder.Property(a => a.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(a => a.CreatedAt).HasDatabaseName("IX_AuthEvents_CreatedAt");
        builder.HasIndex(a => a.EventType).HasDatabaseName("IX_AuthEvents_EventType");
        builder.HasIndex(a => a.Provider).HasDatabaseName("IX_AuthEvents_Provider");
    }
}
