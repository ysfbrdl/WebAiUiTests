namespace Core.Config;

public sealed class AppSettings
{
    public AiSettings AI { get; init; } = new();
    public PlaywrightSettings Playwright { get; init; } = new();
    public ReportingSettings Reporting { get; init; } = new();
    public ApiSettings? Api { get; init; }              // <-- eklendi
}

public sealed class AiSettings
{
    public string Provider { get; init; } = "OpenAI";
    public string Model { get; init; } = "gpt-4o-mini";
    public string ApiKey { get; init; } = "env:OPENAI_API_KEY";
    public double Temperature { get; init; } = 0.0;
}

public sealed class PlaywrightSettings
{
    public bool Headless { get; init; } = true;
    public int DefaultTimeoutMs { get; init; } = 30000;
    public string BaseUrl { get; init; } = "https://www.saucedemo.com";
}

public sealed class ReportingSettings
{
    public string ArtifactsDir { get; init; } = "artifacts";
}

public sealed class ApiSettings                                // <-- eklendi
{
    public string BaseUrl { get; init; } = string.Empty;
}
