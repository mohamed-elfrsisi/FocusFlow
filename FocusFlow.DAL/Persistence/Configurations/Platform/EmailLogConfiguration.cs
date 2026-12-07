namespace FocusFlow.DAL.Persistence.Configurations.Platform;

public class EmailLogConfiguration : IEntityTypeConfiguration<EmailLog>
{
    public void Configure(EntityTypeBuilder<EmailLog> builder)
    {
        builder.ToTable("EmailLogs", table => table.HasCheckConstraint("CK_EmailLogs_Status", "[Status] IN ('Sent','Failed')"));
        builder.HasKey(e => e.EmailLogId);
        builder.Property(e => e.ToEmail).HasMaxLength(256).IsRequired();
        builder.Property(e => e.Subject).HasMaxLength(300).IsRequired();
        builder.Property(e => e.Type).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Status).HasMaxLength(20).HasDefaultValueSql("'Sent'").IsRequired();
        builder.Property(e => e.Error).HasMaxLength(2000);
        builder.Property(e => e.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(e => e.CreatedAt).HasDatabaseName("IX_EmailLogs_CreatedAt");
        builder.HasIndex(e => e.Status).HasDatabaseName("IX_EmailLogs_Status");
    }
}
