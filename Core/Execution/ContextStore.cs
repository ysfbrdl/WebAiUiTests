namespace Core.Execution;

public sealed class ContextStore
{
    private readonly Dictionary<string, object> _bag = new();

    public void Set(string key, object value) => _bag[key] = value;
    public T? Get<T>(string key) => _bag.TryGetValue(key, out var v) ? (T)v : default;

    public string Interpolate(string text)
    {
        foreach (var kv in _bag)
            text = text.Replace("${" + kv.Key + "}", kv.Value?.ToString());
        return Environment.ExpandEnvironmentVariables(text);
    }
}
