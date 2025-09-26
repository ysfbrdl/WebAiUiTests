using Core.Agents;
using Core.Execution;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Core.Integrations;

public sealed class OpenAiClient
{
    private readonly string _apiKey;
    private readonly string _model;
    private readonly HttpClient _http;

    public OpenAiClient(string apiKey, string model)
    {
        _apiKey = apiKey;
        _model = model;
        _http = new HttpClient
        {
            BaseAddress = new Uri("https://api.openai.com/v1/")
        };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
    }

    public async Task<ActionPlan?> GetActionPlanAsync(
    string prompt,
    string domSnapshot,
    string? apiSpec,
    CancellationToken ct)
    {
        var systemPrompt = @"
            You are an expert UI Test Automation Agent.
            Your ONLY task is to analyze the user's instruction and the provided DOM snapshot to create a JSON ActionPlan.
            You must return ONLY a valid JSON object, with no additional text, explanations, or comments.

            The JSON ActionPlan schema is as follows:
            {
              ""Actions"": [
                {
                  ""Action"": ""goto"" | ""click"" | ""type"" | ""waitForVisible"" | ""select"",
                  ""Selector"": {
                    ""Strategy"": ""dataTestId"" | ""role"" | ""label"" | ""text"" | ""css"" | ""id"",
                    ""Name"": ""<role_name>"", // e.g., ""button"", ""link""
                    ""Value"": ""<value>""
                  },
                  ""Value"": ""<text_to_type_or_option_to_select>"",
                  ""IsSecret"": true | false
                }
              ]
            }

            **MANDATORY RULES:**
            1.  **Selector is REQUIRED for 'click', 'type', 'waitForVisible', and 'select' actions.** The plan is INVALID if a selector is missing for these actions.
            2.  Analyze the DOM to find the BEST selector. Prefer `dataTestId` if available. Use `role` for semantic elements (e.g., `""Selector"": { ""Strategy"": ""role"", ""Name"": ""button"", ""Value"": ""Login"" }`). Use `css` for other cases.
            3.  `Selector.Strategy` MUST be one of the allowed values: `dataTestId`, `role`, `label`, `text`, `css`, `id`.
            4.  For `dataTestId`, the `Value` should be the ID inside `[data-test=""...""]`.
            5.  The `Action` must be one of the allowed values. Do not invent new actions.
            6.  Your output MUST be a single, valid JSON object and nothing else.

            **Example 1: Valid Plan**
            User instruction: ""Click the login button""
            DOM: `<button data-test=""login-button"">Login</button>`
            Correct Output:
            {
              ""Actions"": [
                {
                  ""Action"": ""click"",
                  ""Selector"": { ""Strategy"": ""dataTestId"", ""Value"": ""login-button"" }
                }
              ]
            }

            **Example 2: INVALID Plan (Missing Selector)**
            User instruction: ""Click the login button""
            DOM: `<button>Login</button>`
            Incorrect Output (Error):
            {
              ""Actions"": [
                {
                  ""Action"": ""click"" // ERROR: Selector is missing
                }
              ]
            }
            ";

        var userPrompt = $@"
            User instruction:
            {prompt}

            DOM snapshot (truncated):
            {domSnapshot}

            API spec (optional):
            {apiSpec ?? "(none)"}
            ";

        var payload = new
        {
            model = _model,
            messages = new[]
            {
            new { role = "system", content = systemPrompt },
            new { role = "user", content = userPrompt }
        },
            temperature = 0
        };

        var json = JsonSerializer.Serialize(payload);

        for (int attempt = 0; attempt < 3; attempt++)
        {
            var res = await _http.PostAsync("chat/completions",
                new StringContent(json, Encoding.UTF8, "application/json"), ct);

            res.EnsureSuccessStatusCode();
            var body = await res.Content.ReadAsStringAsync(ct);

            using var doc = JsonDocument.Parse(body);

            // 🔹 Token usage log
            if (doc.RootElement.TryGetProperty("usage", out var usageEl))
            {
                var promptTokens = usageEl.GetProperty("prompt_tokens").GetInt32();
                var completionTokens = usageEl.GetProperty("completion_tokens").GetInt32();
                var totalTokens = usageEl.GetProperty("total_tokens").GetInt32();
                Console.WriteLine($"[LLM] Token usage → Prompt={promptTokens}, Completion={completionTokens}, Total={totalTokens}");
            }

            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(content))
                continue;

            // 🧹 sanitize fallback → sadece { ... } içini al
            var raw = content.Trim();
            var match = Regex.Match(raw, @"\{[\s\S]*\}", RegexOptions.Multiline);
            if (match.Success)
                raw = match.Value;

            if (Core.Utils.JsonValidator.IsValidJson(raw))
            {
                return JsonSerializer.Deserialize<ActionPlan>(raw!,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
        }

        throw new InvalidOperationException("LLM did not return valid JSON after 3 attempts.");
    }
}
