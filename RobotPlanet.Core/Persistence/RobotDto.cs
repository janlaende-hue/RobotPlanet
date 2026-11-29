namespace RobotPlanet.Core.Persistence
{
    public class RobotDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string RobotType { get; set; } = string.Empty;
        public int Battery { get; set; }
        public string Group { get; set; } = string.Empty;
    }
}
