namespace FocusFlow.DAL.Persistence.Configurations.Community;

public class ChannelThreadConfiguration : IEntityTypeConfiguration<ChannelThread>
{
    public void Configure(EntityTypeBuilder<ChannelThread> builder)
    {
        builder.ToTable("ChannelThreads");
        builder.HasKey(t => t.ThreadId);
        builder.Property(t => t.Title).HasMaxLength(100).IsRequired();
        builder.Property(t => t.CreatedById).HasMaxLength(450).IsRequired();
        builder.Property(t => t.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(t => t.LastActivityAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(t => t.IsArchived).HasDefaultValue(false);
        builder.HasOne(t => t.Channel).WithMany(c => c.Threads).HasForeignKey(t => t.ChannelId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(t => t.CreatedBy).WithMany().HasForeignKey(t => t.CreatedById).OnDelete(DeleteBehavior.NoAction);
        // RootMessageId is a plain column on purpose: a foreign key here would create a cycle with ChannelMessage.ThreadId.
        builder.HasIndex(t => t.RootMessageId).IsUnique().HasDatabaseName("UX_ChannelThreads_RootMessage");
        builder.HasIndex(t => new { t.ChannelId, t.LastActivityAt }).HasDatabaseName("IX_ChannelThreads_Channel_Activity");
    }
}
