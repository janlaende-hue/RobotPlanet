using System.IO;
using System.Text.Json;
using RobotPlanet.Core.Persistence;

namespace RobotPlanet.Services.Storage
{
    public class JsonWorldStorage : IWorldStorage
    {
        public async Task SaveAsync(WorldDto world, string path, CancellationToken token = default)
        {
            await using FileStream stream = File.Create(path);

            await JsonSerializer.SerializeAsync(stream, world, new JsonSerializerOptions { WriteIndented = true }, token);
        }

        public async Task<WorldDto> LoadAsync(string path, CancellationToken token = default)
        {
            await using FileStream stream = File.OpenRead(path);

            WorldDto? world = await JsonSerializer.DeserializeAsync<WorldDto>(stream, cancellationToken: token);

            if (world == null)
                throw new Exception("JSON file is empty.");

            return world;
        }
    }
}
