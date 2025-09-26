using Core.Agents;
using Core.Domain;
using Core.Drivers;
using Core.Integrations;

// ... mevcut using'ler ...

namespace Core.Execution
{
    public sealed class SuiteOrchestrator
    {
        private readonly IAiTestAgent _agent;
        private readonly IUiAutomation _ui;
        private readonly IActionPlanStore _store;
        private readonly ApiTool? _api;

        public SuiteOrchestrator(IAiTestAgent agent, IUiAutomation ui, IActionPlanStore store, ApiTool? api = null)
            => (_agent, _ui, _store, _api) = (agent, ui, store, api);

        public async Task RunAsync(IEnumerable<Scenario> scenarios, string suite, ReplayMode mode, CancellationToken ct)
        {
            var selected = scenarios.Where(s => s.Suite.Contains(suite)).ToList();
            if (selected.Count == 0)
            {
                Console.WriteLine($"⚠️ No scenarios found for suite '{suite}'.");
                return;
            }

            foreach (var sc in selected)
            {
                Console.WriteLine($"\n===============================");
                Console.WriteLine($"▶ RUNNING SCENARIO: {sc.Name}");
                Console.WriteLine($"   Suite: {suite}, Mode: {mode}");
                Console.WriteLine("===============================\n");

                var ctx = new RunContext(suite, sc.Name, "tr-TR", "1280x800", new ContextStore());
                var exec = new StepExecutor(_agent, _store, _ui, _api, ctx);

                // Preconditions
                int preIndex = 1;
                foreach (var pre in sc.Preconditions)
                {
                    ctx.StepIndex = preIndex++;
                    Console.WriteLine($"[PRECONDITION] {pre}");
                    await exec.ExecuteAsync(new NaturalStep(pre), mode, ct);
                }

                // Steps
                int stepIndex = 1;
                foreach (var st in sc.Steps)
                {
                    ctx.StepIndex = stepIndex++;
                    Console.WriteLine($"[STEP] {st}");
                    await exec.ExecuteAsync(new NaturalStep(st), mode, ct);
                }

                // Assertions (StepIndex istersen burada 0’a çekebilirsin)
                foreach (var asr in sc.Assertions)
                {
                    Console.WriteLine($"[ASSERT] {asr}");
                    await DomAssertions.SimpleAsync(asr, _ui, ct);
                }

                Console.WriteLine($"\n✅ SCENARIO FINISHED: {sc.Name}\n");
            }
        }
    }
}
