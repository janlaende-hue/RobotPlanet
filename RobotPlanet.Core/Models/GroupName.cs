namespace RobotPlanet.Core.Models
{
    public sealed record GroupName
    {
        public static readonly GroupName Default = new("Default");

        public string Value { get; }

        public GroupName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Group name cannot be empty.");
            if (value.Trim().Length > 100)
                throw new ArgumentException("Group name can be at most 100 characters.");

            Value = value.Trim();
        }

        public override string ToString() => Value;
    }
}