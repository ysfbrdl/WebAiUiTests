namespace Core.Agents;


using Core.Domain;
using Core.Execution;


public interface IAiTestAgent
{
    Task<ActionPlan> PlanAsync(NaturalStep step, RunContext ctx, CancellationToken ct);
    Task<AssertionPlan> PlanAssertionAsync(NaturalAssertion assertion, RunContext ctx, CancellationToken ct);
}