namespace FocusFlow.DAL.Persistence.Configurations.Community;

public class UserBlockConfiguration : IEntityTypeConfiguration<UserBlock>
{
    public void Configure(EntityTypeBuilder<UserBlock> builder)
    {
        builder.ToTable("UserBlocks");
        builder.HasKey(b => new { b.UserId, b.BlockedUserId });
        builder.Property(b => b.UserId).HasMaxLength(450).IsRequired();
        builder.Property(b => b.BlockedUserId).HasMaxLength(450).IsRequired();
        builder.Property(b => b.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne(b => b.User).WithMany().HasForeignKey(b => b.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(b => b.BlockedUser).WithMany().HasForeignKey(b => b.BlockedUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(b => b.BlockedUserId).HasDatabaseName("IX_UserBlocks_BlockedUser");
    }
}
