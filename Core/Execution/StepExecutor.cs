using System.Security.Cryptography;
using System.Text;
using Core.Agents;
using Core.Domain;
using Core.Drivers;
using Core.Integrations;

namespace Core.Execution
{
    public sealed class StepExecutor
    {
        private readonly IAiTestAgent _agent;
        private readonly IActionPlanStore _store;
        private readonly IUiAutomation _ui;
        private readonly ApiTool? _api;
        private readonly RunContext _ctx;

        public StepExecutor(IAiTestAgent agent, IActionPlanStore store, IUiAutomation ui, ApiTool? api, RunContext ctx)
            => (_agent, _store, _ui, _api, _ctx) = (agent, store, ui, api, ctx);

        public async Task ExecuteAsync(NaturalStep step, ReplayMode mode, CancellationToken ct = default)
        {
            // CacheKey: Suite|Scenario|StepText
            var cacheKey = Sha256($"{_ctx.Suite}|{_ctx.Scenario}|{step.Text}");

            ActionPlan plan;

            if (mode != ReplayMode.Record && _store.TryLoad(cacheKey, out var cached))
            {
                Console.WriteLine($"[MODE:REPLAY] Using cached plan for step: {step.Text}");
                plan = cached;
            }
            else
            {
                Console.WriteLine($"[MODE:RECORD] Creating new plan for step: {step.Text}");
                plan = await _agent.PlanAsync(step, _ctx, ct);

                // Eski davranış: hash tabanlı kaydet (geri uyumluluk)
                _store.Save(cacheKey, plan);

                // İnsan okunur kayıt (opsiyonel; FileActionPlanStore ise)
                if (_store is FileActionPlanStore pretty)
                {
                    var savedPath = pretty.SavePretty(
                        plan,
                        suiteName: _ctx.Suite,
                        scenarioName: _ctx.Scenario,
                        stepIndex: _ctx.StepIndex > 0 ? _ctx.StepIndex : null,
                        stepText: step.Text
                    );
                    Console.WriteLine($"[PLAN SAVED] {savedPath}");
                }
            }

            await ExecutePlanAsync(plan, ct);
        }

        public async Task ExecutePlanAsync(ActionPlan plan, CancellationToken ct)
        {
            if (plan?.Actions == null || plan.Actions.Count == 0)
                return;

            foreach (var act in plan.Actions)
            {
                var action = (act.Action ?? "").ToLowerInvariant().Trim();

                switch (action)
                {
                    case "goto":
                        await _ui.GotoAsync(act.Value ?? "/", ct);
                        break;

                    case "click":
                        await _ui.ClickAsync(act.Selector!, ct);
                        break;

                    case "type":
                        await _ui.TypeAsync(act.Selector!, act.Value ?? "", act.IsSecret, ct);
                        break;

                    case "select":
                        if (_ui is PlaywrightDriver drvDbg)
                        {
                            var urlNow = await drvDbg.CurrentUrlAsync(ct);
                            Console.WriteLine($"[DBG] before select: url={urlNow}");
                            await drvDbg.WaitForVisibleAsync(act.Selector!, 10000, ct);
                            Console.WriteLine("[DBG] product-sort-container is visible → selecting...");
                        }
                        await _ui.SelectAsync(act.Selector!, act.Value ?? "", ct);
                        break;

                    case "waitforvisible":
                        {
                            var timeout = 30000;
                            await _ui.WaitForVisibleAsync(act.Selector!, timeout, ct);
                            break;
                        }

                    case "waitforurlcontains":
                        {
                            var frag = act.Value ?? "";
                            var to = 15000;
                            if (_ui is PlaywrightDriver drv)
                                await drv.WaitForUrlContainsAsync(frag, to, ct);
                            else
                                Console.WriteLine("[WARN] waitForUrlContains requires PlaywrightDriver");
                            break;
                        }

                    case "screenshot":
                        _ = await _ui.ScreenshotAsync(act.Value ?? "step", ct);
                        break;

                    // İstersen ileride "api" vb. aksiyonlarını da buraya eklersin.
                    default:
                        // bilinmeyen aksiyonları sessizce geçmek yerine logla
                        Console.WriteLine($"[WARN] Unknown action: {act.Action}");
                        break;
                }
            }
        }

        private static string Sha256(string input)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input ?? ""));
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }
    }
}
