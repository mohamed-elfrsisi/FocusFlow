namespace FocusFlow.DAL.Persistence.Configurations.Teams;

public class TeamTaskConfiguration : IEntityTypeConfiguration<TeamTask>
{
    public void Configure(EntityTypeBuilder<TeamTask> builder)
    {
        builder.ToTable("TeamTasks", table => table.HasCheckConstraint("CK_TeamTasks_Priority", "[Priority] IN ('High','Medium','Low')"));
        builder.HasKey(t => t.TeamTaskId);
        builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Priority).HasConversion<string>().HasMaxLength(6).IsRequired();
        builder.Property(t => t.IsDone).HasDefaultValue(false);
        builder.Property(t => t.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(t => t.CompletedAt).HasColumnType("datetime2");
        builder.HasOne(t => t.Team).WithMany(t => t.Tasks).HasForeignKey(t => t.TeamId).OnDelete(DeleteBehavior.Cascade);
    }
}
