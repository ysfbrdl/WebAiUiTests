using System.Text.RegularExpressions;
using Core.Domain;
using Core.Execution;
using Core.Integrations;
using Core.Drivers;

namespace Core.Agents;

public sealed class OpenAiAgent : IAiTestAgent
{
    private readonly OpenAiClient _client;
    private readonly PlaywrightDriver _driver;
    private readonly string? _apiSpec;

    public OpenAiAgent(OpenAiClient client, PlaywrightDriver driver, string? apiSpec = null)
        => (_client, _driver, _apiSpec) = (client, driver, apiSpec);

    public async Task<ActionPlan> PlanAsync(NaturalStep step, RunContext ctx, CancellationToken ct)
    {
        var t = step.Text.Trim();

        // 1) Deterministic fast-path (token harcamaz)
        var deterministic = TryParseDeterministic(t);
        if (deterministic is not null)
            return deterministic;

        // 2) LLM fallback
        var dom = await _driver.DumpDomSnapshotAsync(ct);
        var plan = await _client.GetActionPlanAsync(t, dom, _apiSpec, ct);
        if (plan == null || plan.Actions == null || plan.Actions.Count == 0)
            throw new InvalidOperationException("LLM did not return a valid ActionPlan");

        // 🛡️ Defend against LLM forgetting to navigate first
        if (plan.Actions.Count > 0 && plan.Actions[0].Action != "goto")
        {
            // Convert IReadOnlyList to List, insert, then create a new ActionPlan
            var mutableActions = plan.Actions.ToList();
            mutableActions.Insert(0, new PlayAction("goto", Value: "/"));
            plan = new ActionPlan(mutableActions, plan.Rationale, plan.ApiActions);
        }       

        ValidatePlan(plan);
        return plan;
    }

    private static ActionPlan? TryParseDeterministic(string t)
    {
        var actions = new List<PlayAction>();
        t = t.Trim();

        // --- 1) Open '/path' ---
        if (t.StartsWith("Open ", StringComparison.OrdinalIgnoreCase))
        {
            var url = t.Contains("'") ? t.Split("'")[1] : "/";
            actions.Add(new("goto", Value: url));
            return new ActionPlan(actions, "deterministic-open");
        }

        // --- 2) [data-test=...] tabanlı kurallar ---
        var mDt = Regex.Match(t, @"\[data-test=([^\]]+)\]", RegexOptions.IgnoreCase);
        if (mDt.Success)
        {
            // Keep the original selector format as it appears in the HTML
            var id = mDt.Groups[1].Value.Trim('"', '\'').Trim();

            if (t.StartsWith("Type ", StringComparison.OrdinalIgnoreCase))
            {
                var parts = Regex.Matches(t, "'([^']+)'");
                var value = parts.Count > 0 ? parts[0].Groups[1].Value : "";
                var isSecret = t.Contains("secret(", StringComparison.OrdinalIgnoreCase);
                actions.Add(new("type", new("dataTestId", Value: id), value, isSecret));
                return new ActionPlan(actions, "deterministic-type");
            }

            if (t.StartsWith("Click", StringComparison.OrdinalIgnoreCase))
            {
                actions.Add(new("click", new("dataTestId", Value: id)));
                return new ActionPlan(actions, "deterministic-click");
            }

            // Wait for [data-test=xxx] visible
            if (Regex.IsMatch(t, @"^Wait\s+for\s+\[data-test=([^\]]+)\]\s+visible$", RegexOptions.IgnoreCase))
            {
                actions.Add(new("waitForVisible", new("dataTestId", Value: id)));
                return new ActionPlan(actions, "deterministic-wait");
            }
        }

        // --- 3) CSS click: "Click .selector" ---
        var mCss = Regex.Match(t, @"^Click\s+(\.[A-Za-z0-9_\-\.#\[\]=:'""]+)$", RegexOptions.IgnoreCase);
        if (mCss.Success)
        {
            var css = mCss.Groups[1].Value.Trim();
            actions.Add(new("click", new("css", Value: css)));
            return new ActionPlan(actions, "deterministic-click-css");
        }

        // --- 4) Role click: "Click button 'Login'" ---
        var mRoleBtn = Regex.Match(t, @"^Click\s+button\s+'([^']+)'$", RegexOptions.IgnoreCase);
        if (mRoleBtn.Success)
        {
            var name = mRoleBtn.Groups[1].Value.Trim();
            actions.Add(new("click", new("role", Name: "button", Value: name)));
            return new ActionPlan(actions, "deterministic-click-role");
        }


        // --- fallback: LLM'e bırak ---
        return null;
    }


    private static void ValidatePlan(ActionPlan plan)
    {
        foreach (var a in plan.Actions)
        {
            var needsSelector =
                a.Action?.Equals("click", StringComparison.OrdinalIgnoreCase) == true ||
                a.Action?.Equals("type", StringComparison.OrdinalIgnoreCase) == true ||
                a.Action?.Equals("waitForVisible", StringComparison.OrdinalIgnoreCase) == true;

            if (needsSelector && (a.Selector == null || string.IsNullOrWhiteSpace(a.Selector.Value)))
                throw new InvalidOperationException("Invalid plan: selector value is empty.");
        }
    }

    public Task<AssertionPlan> PlanAssertionAsync(NaturalAssertion assertion, RunContext ctx, CancellationToken ct)
        => Task.FromResult(new AssertionPlan(Array.Empty<AssertionAction>()));
}
