namespace FocusFlow.DAL.Persistence.Configurations.Platform;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(a => a.AuditLogId);
        builder.Property(a => a.AdminUserId).HasMaxLength(450);
        builder.Property(a => a.AdminEmail).HasMaxLength(256).IsRequired();
        builder.Property(a => a.Action).HasMaxLength(100).IsRequired();
        builder.Property(a => a.TargetType).HasMaxLength(50).IsRequired();
        builder.Property(a => a.TargetId).HasMaxLength(100);
        builder.Property(a => a.Details).HasMaxLength(2000);
        builder.Property(a => a.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(a => a.CreatedAt).HasDatabaseName("IX_AuditLogs_CreatedAt");
        builder.HasIndex(a => a.AdminUserId).HasDatabaseName("IX_AuditLogs_Admin");
        builder.HasIndex(a => a.Action).HasDatabaseName("IX_AuditLogs_Action");
        builder.HasIndex(a => new { a.TargetType, a.TargetId }).HasDatabaseName("IX_AuditLogs_Target");
    }
}
