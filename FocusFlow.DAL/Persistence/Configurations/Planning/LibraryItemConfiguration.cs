namespace FocusFlow.DAL.Persistence.Configurations.Planning;

public class LibraryItemConfiguration : IEntityTypeConfiguration<LibraryItem>
{
    public void Configure(EntityTypeBuilder<LibraryItem> builder)
    {
        builder.ToTable("LibraryItems");
        builder.HasKey(l => l.ItemId);
        builder.Property(l => l.ItemName).HasMaxLength(150).IsRequired();
        builder.Property(l => l.FilePath).HasMaxLength(500).IsRequired();
        builder.Property(l => l.FileType).HasMaxLength(20).IsRequired();
        builder.Property(l => l.FileSize).HasColumnType("bigint");
        builder.Property(l => l.UploadedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne(l => l.User).WithMany(u => u.LibraryItems).HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(l => l.UserId).HasDatabaseName("IX_Library_User");
    }
}
