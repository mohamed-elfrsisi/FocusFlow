namespace FocusFlow.DAL.Persistence.Configurations.Notifications;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications", table => table.HasCheckConstraint("CK_Notifications_NotifType",
            "[NotifType] IN ('SessionStarted','JoinRequest','RequestAccepted','RequestRejected','Announcement','Mention','ThreadReply','DirectMessage','FriendRequest','FriendAccepted','SpamMuted','TaskAssigned')"));
        builder.HasKey(n => n.NotificationId);
        builder.Property(n => n.NotifType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(n => n.Message).HasMaxLength(300).IsRequired();
        builder.Property(n => n.IsRead).HasDefaultValue(false);
        builder.Property(n => n.IsEmailed).HasDefaultValue(false);
        builder.Property(n => n.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne(n => n.User).WithMany(u => u.Notifications).HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(n => new { n.UserId, n.IsRead }).HasDatabaseName("IX_Notifications_User");
    }
}
