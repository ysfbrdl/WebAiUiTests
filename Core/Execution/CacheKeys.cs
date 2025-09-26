using System.Security.Cryptography;
using System.Text;
using Core.Domain;


namespace Core.Execution;


public static class CacheKeys
{
    public static string For(NaturalStep step, RunContext ctx)
    {
        var raw = $"{ctx.ScenarioName}|{ctx.Locale}|{ctx.Viewport}|{step.Text}";
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();
    }
}