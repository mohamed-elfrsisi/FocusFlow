namespace FocusFlow.DAL.Persistence.Configurations.Community;

public class ChannelMessageConfiguration : IEntityTypeConfiguration<ChannelMessage>
{
    public void Configure(EntityTypeBuilder<ChannelMessage> builder)
    {
        builder.ToTable("ChannelMessages");
        builder.HasKey(m => m.MessageId);
        builder.Property(m => m.Content).HasMaxLength(2000).IsRequired();
        builder.Property(m => m.AttachmentUrl).HasMaxLength(400);
        builder.Property(m => m.AttachmentName).HasMaxLength(255);
        builder.Property(m => m.AttachmentKind).HasMaxLength(16);
        builder.Property(m => m.SenderId).HasMaxLength(450).IsRequired();
        builder.Property(m => m.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(m => m.EditedAt).HasColumnType("datetime2");
        builder.Property(m => m.IsDeleted).HasDefaultValue(false);
        builder.HasOne(m => m.Channel).WithMany(c => c.Messages).HasForeignKey(m => m.ChannelId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(m => m.Thread).WithMany(t => t.Messages).HasForeignKey(m => m.ThreadId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(m => m.Sender).WithMany().HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(m => new { m.ChannelId, m.ThreadId, m.MessageId }).HasDatabaseName("IX_ChannelMessages_Channel_Thread_Id");
        builder.HasIndex(m => new { m.SenderId, m.CreatedAt }).HasDatabaseName("IX_ChannelMessages_Sender_Created");
    }
}
