namespace Pulse.Abstractions.Models
{
    /// <summary>
    /// Represents a trading group
    /// </summary>
    public class Group
    {
        public string Name { get; set; } = string.Empty;
        public bool Enable { get; set; }
        public string Description { get; set; } = string.Empty;
    }
}

