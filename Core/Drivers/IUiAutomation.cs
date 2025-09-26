using Core.Domain;


namespace Core.Drivers;


public interface IUiAutomation : IAsyncDisposable
{
    Task InitAsync(string baseUrl, bool headless, int defaultTimeoutMs);
    Task GotoAsync(string url, CancellationToken ct);
    Task ClickAsync(LocatorSelector selector, CancellationToken ct);
    Task TypeAsync(LocatorSelector selector, string text, bool isSecret, CancellationToken ct);
    Task WaitForVisibleAsync(LocatorSelector selector, int timeoutMs, CancellationToken ct);
    Task<string> CurrentUrlAsync(CancellationToken ct);
    Task<byte[]> ScreenshotAsync(string label, CancellationToken ct);
    Task SelectAsync(LocatorSelector selector, string valueOrLabel, CancellationToken ct);
}