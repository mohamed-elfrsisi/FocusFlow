namespace FocusFlow.DAL.Persistence.Configurations.Community;

public class FriendshipConfiguration : IEntityTypeConfiguration<Friendship>
{
    public void Configure(EntityTypeBuilder<Friendship> builder)
    {
        builder.ToTable("Friendships", table => table.HasCheckConstraint("CK_Friendships_Status", "[Status] IN ('Pending','Accepted','Declined')"));
        builder.HasKey(f => f.FriendshipId);
        builder.Property(f => f.RequesterId).HasMaxLength(450).IsRequired();
        builder.Property(f => f.AddresseeId).HasMaxLength(450).IsRequired();
        builder.Property(f => f.Status).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(f => f.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(f => f.RespondedAt).HasColumnType("datetime2");
        builder.HasOne(f => f.Requester).WithMany().HasForeignKey(f => f.RequesterId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(f => f.Addressee).WithMany().HasForeignKey(f => f.AddresseeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(f => new { f.RequesterId, f.AddresseeId }).IsUnique().HasDatabaseName("UX_Friendships_Pair");
        builder.HasIndex(f => f.AddresseeId).HasDatabaseName("IX_Friendships_Addressee");
    }
}
