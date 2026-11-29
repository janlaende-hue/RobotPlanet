using System.IO;
using System.Xml.Serialization;
using RobotPlanet.Core.Persistence;

namespace RobotPlanet.Services.Storage
{
    public class XmlWorldStorage : IWorldStorage
    {
        public async Task SaveAsync(WorldDto world, string path, CancellationToken token = default)
        {
            XmlSerializer serializer = new XmlSerializer(typeof(WorldDto));

            using FileStream stream = File.Create(path);
            serializer.Serialize(stream, world);

            await Task.CompletedTask;
        }

        public async Task<WorldDto> LoadAsync(string path, CancellationToken token = default)
        {
            XmlSerializer serializer = new XmlSerializer(typeof(WorldDto));

            using FileStream stream = File.OpenRead(path);
            WorldDto? world = serializer.Deserialize(stream) as WorldDto;

            if (world == null)
                throw new Exception("XML file is empty.");

            return await Task.FromResult(world);
        }
    }
}
