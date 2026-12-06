namespace RobotPlanet.Services.Storage.EfCore
{
    public abstract class RobotRecord
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Battery { get; set; }

        public int GroupId { get; set; }
        public RobotGroupRecord Group { get; set; } = null!;
    }

    public class CleanerBotRecord : RobotRecord { }
    public class ExplorerBotRecord : RobotRecord { }
    public class RepairBotRecord : RobotRecord { }
    public class GuardBotRecord : RobotRecord { }
    public class BuilderBotRecord : RobotRecord { }
    public class ChefBotRecord : RobotRecord { }
    public class MinerBotRecord : RobotRecord { }
    public class FarmerBotRecord : RobotRecord { }
    public class FailBotRecord : RobotRecord { }

    public class RobotGroupRecord
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public List<RobotRecord> Robots { get; set; } = new();
    }
}