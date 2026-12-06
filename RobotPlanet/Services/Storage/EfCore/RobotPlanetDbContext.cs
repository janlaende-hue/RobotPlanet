using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using RobotPlanet.Core.Models;

namespace RobotPlanet.Services.Storage.EfCore
{
    public class RobotPlanetDbContext : DbContext
    {
        public const string ConnectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=RobotPlanetDb;Trusted_Connection=True;";

        public RobotPlanetDbContext(DbContextOptions<RobotPlanetDbContext> options) : base(options) { }

        public DbSet<RobotRecord> Robots => Set<RobotRecord>();
        public DbSet<RobotGroupRecord> RobotGroups => Set<RobotGroupRecord>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<RobotGroupRecord>(b =>
            {
                b.ToTable("RobotGroups");
                b.HasKey(g => g.Id);
                b.Property(g => g.Name).HasMaxLength(100).IsRequired();
            });

            modelBuilder.Entity<RobotRecord>(b =>
            {
                b.ToTable("Robots", t => t.HasCheckConstraint("CK_Robots_Battery", "[Battery] BETWEEN 0 AND 100"));
                b.HasKey(r => r.Id);
                b.Property(r => r.Id).ValueGeneratedNever();
                b.Property(r => r.Name).HasMaxLength(100).IsRequired();

                b.HasDiscriminator<string>("RobotType")
                    .HasValue<CleanerBotRecord>(nameof(CleanerBot))
                    .HasValue<ExplorerBotRecord>(nameof(ExplorerBot))
                    .HasValue<RepairBotRecord>(nameof(RepairBot))
                    .HasValue<GuardBotRecord>(nameof(GuardBot))
                    .HasValue<BuilderBotRecord>(nameof(BuilderBot))
                    .HasValue<ChefBotRecord>(nameof(ChefBot))
                    .HasValue<MinerBotRecord>(nameof(MinerBot))
                    .HasValue<FarmerBotRecord>(nameof(FarmerBot))
                    .HasValue<FailBotRecord>(nameof(FailBot));
                b.Property<string>("RobotType").HasMaxLength(50);

                b.HasOne(r => r.Group)
                    .WithMany(g => g.Robots)
                    .HasForeignKey(r => r.GroupId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
    public class RobotPlanetDbContextDesignFactory : IDesignTimeDbContextFactory<RobotPlanetDbContext>
    {
        public RobotPlanetDbContext CreateDbContext(string[] args) =>
            new(new DbContextOptionsBuilder<RobotPlanetDbContext>()
                .UseSqlServer(RobotPlanetDbContext.ConnectionString).Options);
    }
}