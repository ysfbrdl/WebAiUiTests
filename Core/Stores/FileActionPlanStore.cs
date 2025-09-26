using Core.Agents;
using Core.Domain;
using Core.Utils;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Core.Execution;

public sealed class FileActionPlanStore : IActionPlanStore
{
    private readonly string _root;

    public FileActionPlanStore(string root)
    {
        _root = Path.GetFullPath(root);
        Directory.CreateDirectory(Path.Combine(_root, "plans"));
    }

    public bool TryLoad(string cacheKey, out ActionPlan plan)
    {
        var file = Path.Combine(_root, "plans", ".cache", cacheKey + ".json");
        if (File.Exists(file))
        {
            var json = File.ReadAllText(file);
            plan = JsonSerializer.Deserialize<ActionPlan>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
            return true;
        }

        plan = new ActionPlan(new List<PlayAction>(), "not-found");
        return false;
    }

    public void Save(string cacheKey, ActionPlan plan)
    {
        var file = Path.Combine(_root, "plans", ".cache", cacheKey + ".json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        var json = JsonSerializer.Serialize(plan, new JsonSerializerOptions
        {
            WriteIndented = true
        });
        File.WriteAllText(file, json);
    }

    // ==== NEW: Save with a human-readable filename (optional helper) ====

    public string SavePretty(ActionPlan plan, string? suiteName, string? scenarioName, int? stepIndex, string? stepText)
    {
        var suite = Slug.Slugify(suiteName, 40);
        var scenario = Slug.Slugify(scenarioName, 60);
        var stepSlug = Slug.Slugify(stepText, 60);

        var json = JsonSerializer.Serialize(plan, new JsonSerializerOptions { WriteIndented = true });
        var hash8 = Hash8(json);
        var stepPart = stepIndex.HasValue ? $"step-{stepIndex.Value:D2}" : "step";

        var dir = Path.Combine(_root, "plans", suite, scenario);
        Directory.CreateDirectory(dir);

        var fileName = $"{stepPart}--{stepSlug}--{hash8}.json";
        var fullPath = Path.Combine(dir, fileName);
        File.WriteAllText(fullPath, json);

        return fullPath;
    }

    private static string Hash8(string content)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(content ?? ""));
        // first 4 bytes = 8 hex
        return BitConverter.ToString(bytes, 0, 4).Replace("-", "").ToLowerInvariant();
    }
}
