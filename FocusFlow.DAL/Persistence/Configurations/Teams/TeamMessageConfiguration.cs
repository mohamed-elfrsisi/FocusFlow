namespace FocusFlow.DAL.Persistence.Configurations.Teams;

public class TeamMessageConfiguration : IEntityTypeConfiguration<TeamMessage>
{
    public void Configure(EntityTypeBuilder<TeamMessage> builder)
    {
        builder.ToTable("TeamMessages");
        builder.HasKey(m => m.MessageId);
        builder.Property(m => m.Content).HasMaxLength(1000).IsRequired();
        builder.Property(m => m.AttachmentUrl).HasMaxLength(400);
        builder.Property(m => m.AttachmentName).HasMaxLength(255);
        builder.Property(m => m.AttachmentKind).HasMaxLength(16);
        builder.Property(m => m.SentAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne(m => m.Team).WithMany(t => t.Messages).HasForeignKey(m => m.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(m => m.Sender).WithMany(u => u.TeamMessages).HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(m => new { m.TeamId, m.SentAt }).HasDatabaseName("IX_TeamMessages_Team_Sent");
    }
}
