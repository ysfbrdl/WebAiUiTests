namespace Core.Domain;


public sealed class Scenario
{
    public string Name { get; set; } = string.Empty;
    public List<string> Suite { get; set; } = new();
    public List<string> Preconditions { get; set; } = new();
    public List<string> Steps { get; set; } = new();
    public List<string> Assertions { get; set; } = new();
    public Dictionary<string, object>? Metadata { get; set; }
}