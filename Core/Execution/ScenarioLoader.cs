using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using Core.Domain;


namespace Core.Execution;


public static class ScenarioLoader
{
    public static IReadOnlyList<Scenario> Load(string path)
    {
        var yaml = File.ReadAllText(path);
        var d = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();
        var list = d.Deserialize<List<Scenario>>(yaml);
        return list ?? new List<Scenario>();
    }
}