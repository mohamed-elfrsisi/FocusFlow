namespace FocusFlow.DAL.Persistence.Configurations.Community;

public class DirectMessageReactionConfiguration : IEntityTypeConfiguration<DirectMessageReaction>
{
    public void Configure(EntityTypeBuilder<DirectMessageReaction> builder)
    {
        builder.ToTable("DirectMessageReactions");
        builder.HasKey(r => r.ReactionId);
        builder.Property(r => r.UserId).HasMaxLength(450).IsRequired();
        builder.Property(r => r.Emoji).HasMaxLength(32).IsRequired();
        builder.Property(r => r.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne(r => r.Message).WithMany(m => m.Reactions).HasForeignKey(r => r.DirectMessageId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(r => new { r.DirectMessageId, r.UserId, r.Emoji }).IsUnique().HasDatabaseName("UX_DirectMessageReactions_Message_User_Emoji");
    }
}
