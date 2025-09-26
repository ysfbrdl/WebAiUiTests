using System.Net.Http.Json;
using Core.Agents;
using Core.Execution;

namespace Core.Integrations;

public sealed class ApiTool
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;

    public ApiTool(string baseUrl)
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    }

    public async Task<object?> ExecuteAsync(ApiAction a, RunContext ctx, CancellationToken ct)
    {
        var url = _baseUrl + a.Path;
        if (a.Query is { Count: > 0 })
        {
            var q = string.Join('&', a.Query.Select(kv =>
                $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(Convert.ToString(kv.Value) ?? "")}"));
            url += (url.Contains('?') ? "&" : "?") + q;
        }

        using var req = new HttpRequestMessage(new HttpMethod(a.Method), url);
        if (a.Headers is not null)
            foreach (var kv in a.Headers)
                req.Headers.TryAddWithoutValidation(kv.Key, ctx.Context.Interpolate(kv.Value));

        if (a.Body is not null)
        {
            var bodyJson = System.Text.Json.JsonSerializer.Serialize(a.Body);
            req.Content = new StringContent(bodyJson, System.Text.Encoding.UTF8, "application/json");
        }

        using var res = await _http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();

        var media = res.Content.Headers.ContentType?.MediaType ?? "application/json";
        object? payload = media.Contains("json")
            ? await res.Content.ReadFromJsonAsync<object>(cancellationToken: ct)
            : await res.Content.ReadAsStringAsync(ct);

        if (!string.IsNullOrEmpty(a.SaveAs))
            ctx.Context.Set(a.SaveAs!, payload!);

        return payload;
    }
}
