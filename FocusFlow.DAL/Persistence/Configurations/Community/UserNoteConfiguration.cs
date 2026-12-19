namespace FocusFlow.DAL.Persistence.Configurations.Community;

public class UserNoteConfiguration : IEntityTypeConfiguration<UserNote>
{
    public void Configure(EntityTypeBuilder<UserNote> builder)
    {
        builder.ToTable("UserNotes");
        builder.HasKey(n => n.UserNoteId);
        builder.Property(n => n.OwnerId).HasMaxLength(450).IsRequired();
        builder.Property(n => n.TargetUserId).HasMaxLength(450).IsRequired();
        builder.Property(n => n.Body).HasMaxLength(280).IsRequired();
        builder.Property(n => n.UpdatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne(n => n.Owner).WithMany().HasForeignKey(n => n.OwnerId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(n => n.TargetUser).WithMany().HasForeignKey(n => n.TargetUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(n => new { n.OwnerId, n.TargetUserId }).IsUnique().HasDatabaseName("UX_UserNotes_Owner_Target");
    }
}
