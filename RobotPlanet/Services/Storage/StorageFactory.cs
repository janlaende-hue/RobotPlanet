using RobotPlanet.Core.Persistence;

namespace RobotPlanet.Services.Storage
{
    public interface IStorageFactory
    {
        IWorldStorage Create(string storageType);
        string DatabaseImplementation { get; }
    }

    public class StorageFactory : IStorageFactory
    {
        private readonly IWorldStorage databaseStorage;
        public StorageFactory(IWorldStorage databaseStorage)
        {
            this.databaseStorage = databaseStorage;
        }

        public string DatabaseImplementation => databaseStorage.GetType().Name;

        public IWorldStorage Create(string storageType)
        {
            switch (storageType)
            {
                case "XML":
                    return new XmlWorldStorage();
                case "LocalDB":
                    return databaseStorage;
                default:
                    return new JsonWorldStorage();
            }
        }
    }
}