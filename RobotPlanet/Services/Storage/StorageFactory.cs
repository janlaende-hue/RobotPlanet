using RobotPlanet.Core.Persistence;

namespace RobotPlanet.Services.Storage
{
    public static class StorageFactory
    {
        public static IWorldStorage Create(string storageType)
        {
            switch (storageType)
            {
                case "XML":
                    return new XmlWorldStorage();
                case "LocalDB":
                    return new SqlWorldStorage();
                default:
                    return new JsonWorldStorage();
            }
        }
    }
}
