using System.ComponentModel;
using Spectre.Console.Cli;
using Core.Config;
using Core.Execution;
using Core.Agents;
using Core.Drivers;
using Core.Integrations;

namespace Cli;

public sealed class RunSuiteCommand : AsyncCommand<RunSuiteCommand.Settings>
{
    public sealed class Settings : CommandSettings
    {
        [CommandOption("--suite <SUITE>")]
        [Description("Suite name (e.g., Smoke, Regression)")]
        public string Suite { get; set; } = "Smoke";

        [CommandOption("--mode <MODE>")]
        [Description("Record | Replay | Auto")]
        public string Mode { get; set; } = "Record";
    }

    public override async Task<int> ExecuteAsync(CommandContext context, Settings settings)
    {
        var cfgPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(cfgPath))
            throw new FileNotFoundException($"appsettings.json not found at: {cfgPath}");

        var cfg = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(
            File.ReadAllText(cfgPath),
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        ) ?? throw new Exception("appsettings.json could not be parsed (cfg == null).");

        // 🔑 OpenAI API key & model
        var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (string.IsNullOrEmpty(apiKey))
            throw new InvalidOperationException("OPENAI_API_KEY environment variable is not set");
        var model = "gpt-4o-mini"; // veya "gpt-4.1"

        // 🌐 UI driver
        await using IUiAutomation ui = new PlaywrightDriver();
        await ui.InitAsync(cfg.Playwright.BaseUrl, cfg.Playwright.Headless, cfg.Playwright.DefaultTimeoutMs);

        // 🤖 LLM client
        var client = new OpenAiClient(apiKey, model);

        // 🧠 Agent
        IAiTestAgent agent = new OpenAiAgent(client, (PlaywrightDriver)ui);

        // 📦 Action plan store
        IActionPlanStore store = new FileActionPlanStore(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "RecordedTestPlans"));

        // (opsiyonel) API tool
        var api = string.IsNullOrWhiteSpace(cfg.Api?.BaseUrl) ? null
                 : new ApiTool(cfg.Api!.BaseUrl);

        // 📜 Senaryoları yükle
        var suitesPath = Path.Combine(AppContext.BaseDirectory, "Suites", "scenarios.yaml");
        if (!File.Exists(suitesPath))
            throw new FileNotFoundException($"Suites/scenarios.yaml not found at: {suitesPath}");

        var scenarios = ScenarioLoader.Load(suitesPath);
        if (scenarios == null || scenarios.Count == 0)
            throw new Exception($"No scenarios loaded from {suitesPath}. Check YAML format.");

        // 🚀 Çalıştır
        var orchestrator = new SuiteOrchestrator(agent, ui, store, api);
        var mode = Enum.Parse<ReplayMode>(settings.Mode, true);
        await orchestrator.RunAsync(scenarios, settings.Suite, mode, CancellationToken.None);

        return 0;
    }
}
