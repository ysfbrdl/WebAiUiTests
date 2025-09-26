using Core.Agents;


namespace Core.Execution;


public interface IActionPlanStore
{
    bool TryLoad(string key, out ActionPlan plan);
    void Save(string key, ActionPlan plan);
}