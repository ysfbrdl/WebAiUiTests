namespace Core.Execution;

public sealed class RunContext
{
    public string Suite { get; }
    public string Scenario { get; }
    public string Locale { get; }
    public string Viewport { get; }
    public ContextStore Store { get; }
    public int StepIndex { get; set; } = 0;

    public string ScenarioName => Scenario;

    public ContextStore Context => Store;

    public string SuiteName => Suite;

    public string Culture => Locale;

    public RunContext(string suite, string scenario, string locale, string viewport, ContextStore store)
        => (Suite, Scenario, Locale, Viewport, Store) = (suite, scenario, locale, viewport, store);
}
