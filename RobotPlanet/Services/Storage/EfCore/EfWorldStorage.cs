using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using RobotPlanet.Core.Persistence;

namespace RobotPlanet.Services.Storage.EfCore
{
    public class EfWorldStorage : IWorldStorage
    {
        private readonly IDbContextFactory<RobotPlanetDbContext> contextFactory;

        public EfWorldStorage(IDbContextFactory<RobotPlanetDbContext> contextFactory)
        {
            this.contextFactory = contextFactory;
        }

        public async Task SaveAsync(WorldDto world, string path, CancellationToken token = default)
        {
            await using RobotPlanetDbContext db = await contextFactory.CreateDbContextAsync(token);
            await using var transaction = await db.Database.BeginTransactionAsync(token);

            await db.Robots.ExecuteDeleteAsync(token);
            await db.RobotGroups.ExecuteDeleteAsync(token);

            Dictionary<string, RobotGroupRecord> groups = new Dictionary<string, RobotGroupRecord>();

            foreach (RobotDto dto in world.Robots)
            {
                if (!groups.ContainsKey(dto.Group))
                    groups[dto.Group] = new RobotGroupRecord { Name = dto.Group };

                RobotRecord record = CreateRecord(db.Model, dto.RobotType);
                record.Id = dto.Id;
                record.Name = dto.Name;
                record.Battery = dto.Battery;
                record.Group = groups[dto.Group];

                db.Robots.Add(record);
            }

            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }

        public async Task<WorldDto> LoadAsync(string path, CancellationToken token = default)
        {
            await using RobotPlanetDbContext db = await contextFactory.CreateDbContextAsync(token);
            List<RobotRecord> records = await db.Robots
                .AsNoTracking()
                .Include(r => r.Group)
                .ToListAsync(token);

            WorldDto world = new WorldDto();
            foreach (RobotRecord r in records)
            {
                world.Robots.Add(new RobotDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    RobotType = (string)db.Model.FindEntityType(r.GetType())!.GetDiscriminatorValue()!,
                    Battery = r.Battery,
                    Group = r.Group.Name
                });
            }
            return world;
        }
        private static RobotRecord CreateRecord(IModel model, string robotType)
        {
            IEntityType? type = model.FindEntityType(typeof(RobotRecord))!
                .GetDerivedTypesInclusive()
                .FirstOrDefault(t => !t.ClrType.IsAbstract && Equals(t.GetDiscriminatorValue(), robotType));

            if (type == null)
                throw new InvalidOperationException($"Unknown robot type: {robotType}");

            return (RobotRecord)Activator.CreateInstance(type.ClrType)!;
        }
    }
}