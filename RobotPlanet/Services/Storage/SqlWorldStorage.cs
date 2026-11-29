using Microsoft.Data.SqlClient;
using RobotPlanet.Core.Persistence;

namespace RobotPlanet.Services.Storage
{
    public class SqlWorldStorage : IWorldStorage
    {
        private const string MasterConnection = @"Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;";
        private const string ConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=RobotPlanetDb;Trusted_Connection=True;";

        public async Task SaveAsync(WorldDto world, string path, CancellationToken token = default)
        {
            await CreateDatabase();

            using SqlConnection connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(token);


            using SqlTransaction transaction = connection.BeginTransaction();

            try
            {
                SqlCommand delete = new SqlCommand("DELETE FROM Robots; DELETE FROM RobotGroups;", connection, transaction);
                await delete.ExecuteNonQueryAsync(token);

                Dictionary<string, int> groupIds = new Dictionary<string, int>();

                foreach (RobotDto robot in world.Robots)
                {
                    if (!groupIds.ContainsKey(robot.Group))
                    {
                        SqlCommand insertGroup = new SqlCommand(
                            "INSERT INTO RobotGroups (Name) OUTPUT INSERTED.Id VALUES (@name);", connection, transaction);
                        insertGroup.Parameters.AddWithValue("@name", robot.Group);

                        int groupId = (int)(await insertGroup.ExecuteScalarAsync(token))!;
                        groupIds[robot.Group] = groupId;
                    }

                    SqlCommand insertRobot = new SqlCommand(
                        "INSERT INTO Robots (Id, Name, RobotType, Battery, GroupId) VALUES (@id, @name, @type, @battery, @groupId);",
                        connection, transaction);
                    insertRobot.Parameters.AddWithValue("@id", robot.Id);
                    insertRobot.Parameters.AddWithValue("@name", robot.Name);
                    insertRobot.Parameters.AddWithValue("@type", robot.RobotType);
                    insertRobot.Parameters.AddWithValue("@battery", robot.Battery);
                    insertRobot.Parameters.AddWithValue("@groupId", groupIds[robot.Group]);
                    await insertRobot.ExecuteNonQueryAsync(token);
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task<WorldDto> LoadAsync(string path, CancellationToken token = default)
        {
            await CreateDatabase();

            WorldDto world = new WorldDto();

            using SqlConnection connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(token);

            SqlCommand command = new SqlCommand(
                @"SELECT r.Id, r.Name, r.RobotType, r.Battery, g.Name
                  FROM Robots r
                  JOIN RobotGroups g ON r.GroupId = g.Id", connection);

            using SqlDataReader reader = await command.ExecuteReaderAsync(token);

            while (await reader.ReadAsync(token))
            {
                world.Robots.Add(new RobotDto
                {
                    Id = reader.GetGuid(0),
                    Name = reader.GetString(1),
                    RobotType = reader.GetString(2),
                    Battery = reader.GetInt32(3),
                    Group = reader.GetString(4)
                });
            }

            return world;
        }

        private async Task CreateDatabase()
        {
            using (SqlConnection master = new SqlConnection(MasterConnection))
            {
                await master.OpenAsync();
                SqlCommand createDb = new SqlCommand(
                    "IF DB_ID('RobotPlanetDb') IS NULL CREATE DATABASE RobotPlanetDb;", master);
                await createDb.ExecuteNonQueryAsync();
            }

            using (SqlConnection connection = new SqlConnection(ConnectionString))
            {
                await connection.OpenAsync();
                SqlCommand createTables = new SqlCommand(
                    @"IF OBJECT_ID('RobotGroups') IS NULL
                      CREATE TABLE RobotGroups (
                          Id INT IDENTITY(1,1) PRIMARY KEY,
                          Name NVARCHAR(100) NOT NULL
                      );

                      IF OBJECT_ID('Robots') IS NULL
                      CREATE TABLE Robots (
                          Id UNIQUEIDENTIFIER PRIMARY KEY,
                          Name NVARCHAR(100) NOT NULL,
                          RobotType NVARCHAR(50) NOT NULL,
                          Battery INT NOT NULL,
                          GroupId INT NOT NULL FOREIGN KEY REFERENCES RobotGroups(Id)
                      );", connection);
                await createTables.ExecuteNonQueryAsync();
            }
        }
    }
}
