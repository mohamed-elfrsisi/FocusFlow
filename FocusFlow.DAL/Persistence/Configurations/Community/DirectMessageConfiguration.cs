namespace FocusFlow.DAL.Persistence.Configurations.Community;

public class DirectMessageConfiguration : IEntityTypeConfiguration<DirectMessage>
{
    public void Configure(EntityTypeBuilder<DirectMessage> builder)
    {
        builder.ToTable("DirectMessages");
        builder.HasKey(m => m.DirectMessageId);
        builder.Property(m => m.Content).HasMaxLength(2000).IsRequired();
        builder.Property(m => m.AttachmentUrl).HasMaxLength(400);
        builder.Property(m => m.AttachmentName).HasMaxLength(255);
        builder.Property(m => m.AttachmentKind).HasMaxLength(16);
        builder.Property(m => m.SenderId).HasMaxLength(450).IsRequired();
        builder.Property(m => m.SentAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(m => m.ReadAt).HasColumnType("datetime2");
        builder.Property(m => m.EditedAt).HasColumnType("datetime2");
        builder.Property(m => m.IsDeleted).HasDefaultValue(false).IsRequired();
        builder.HasOne(m => m.Conversation).WithMany(c => c.Messages).HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(m => m.Sender).WithMany().HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(m => new { m.ConversationId, m.DirectMessageId }).HasDatabaseName("IX_DirectMessages_Conversation_Id");
        builder.HasIndex(m => new { m.SenderId, m.SentAt }).HasDatabaseName("IX_DirectMessages_Sender_Sent");
    }
}
