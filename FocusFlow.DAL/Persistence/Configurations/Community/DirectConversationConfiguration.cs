namespace FocusFlow.DAL.Persistence.Configurations.Community;

public class DirectConversationConfiguration : IEntityTypeConfiguration<DirectConversation>
{
    public void Configure(EntityTypeBuilder<DirectConversation> builder)
    {
        builder.ToTable("DirectConversations");
        builder.HasKey(c => c.ConversationId);
        builder.Property(c => c.UserLowId).HasMaxLength(450).IsRequired();
        builder.Property(c => c.UserHighId).HasMaxLength(450).IsRequired();
        builder.Property(c => c.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(c => c.LastMessageAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne(c => c.UserLow).WithMany().HasForeignKey(c => c.UserLowId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(c => c.UserHigh).WithMany().HasForeignKey(c => c.UserHighId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(c => new { c.UserLowId, c.UserHighId }).IsUnique().HasDatabaseName("UX_DirectConversations_Pair");
        builder.HasIndex(c => c.UserHighId).HasDatabaseName("IX_DirectConversations_High");
    }
}
