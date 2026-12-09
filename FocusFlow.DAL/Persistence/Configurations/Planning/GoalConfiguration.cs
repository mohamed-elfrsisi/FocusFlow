namespace FocusFlow.DAL.Persistence.Configurations.Planning;

public class GoalConfiguration : IEntityTypeConfiguration<Goal>
{
    public void Configure(EntityTypeBuilder<Goal> builder)
    {
        builder.ToTable("Goals", table =>
        {
            table.HasCheckConstraint("CK_Goals_GoalType", "[GoalType] IN ('Daily','Weekly')");
            table.HasCheckConstraint("CK_Goals_TargetTasks", "[TargetTasks] > 0");
        });
        builder.HasKey(g => g.GoalId);
        builder.Property(g => g.GoalType).HasConversion<string>().HasMaxLength(6).IsRequired();
        builder.Property(g => g.StartDate).HasColumnType("date").HasDefaultValueSql("CAST(SYSUTCDATETIME() AS DATE)");
        builder.HasOne(g => g.User).WithMany(u => u.Goals).HasForeignKey(g => g.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasAlternateKey(g => new { g.UserId, g.GoalType }).HasName("UQ_Goals_User_Type");
    }
}
