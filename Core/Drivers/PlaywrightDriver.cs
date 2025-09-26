using Core.Domain;
using Microsoft.Playwright;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Core.Drivers;

public sealed class PlaywrightDriver : IUiAutomation
{
    private IPlaywright? _pw;
    private IBrowser? _browser;
    private IPage? _page;

    public async Task InitAsync(string baseUrl, bool headless, int defaultTimeoutMs)
    {
        _pw = await Microsoft.Playwright.Playwright.CreateAsync();
        _browser = await _pw.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = headless });
        var ctx = await _browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = baseUrl });
        _page = await ctx.NewPageAsync();
        _page.SetDefaultTimeout(defaultTimeoutMs);
    }

    // 🔧 Strategy -> ILocator (alias destekli)
    private ILocator L(LocatorSelector s)
    {
        var strategy = (s.Strategy ?? "").Trim();
        var value = s.Value ?? "";
        var name = s.Name ?? "";

        // normalize
        var key = strategy.Replace("_", "").Replace("-", "").ToLowerInvariant();
        // ör: "data-test" -> "datatest", "data-testid" -> "datatestid"

        switch (key)
        {
            case "label":
                return _page!.GetByLabel(name != "" ? name : value);

            case "role":
                {
                    var roleStr = name != "" ? name : "button";
                    var ariaRole = ParseRole(roleStr);
                    return _page!.GetByRole(ariaRole, new() { Name = value }).First;
                }

            case "text":
                return _page!.GetByText(value, new() { Exact = true });

            case "datatest":
            case "datatestid":
            case "datatestidattr":
            case "testid":
            case "datatestattr":
                return _page!.Locator($"[data-test='{value}']");

            case "css":
                return _page!.Locator($"[data-test='{value}']");

            case "id":
                return _page!.Locator($"#{value}");

            default:
                return _page!.Locator(value);
        }
    }


    public async Task GotoAsync(string url, CancellationToken ct)
        => await _page!.GotoAsync(url, new() { WaitUntil = WaitUntilState.NetworkIdle });

    public async Task ClickAsync(LocatorSelector selector, CancellationToken ct)
        => await L(selector).ClickAsync();

    public async Task TypeAsync(LocatorSelector selector, string text, bool isSecret, CancellationToken ct)
    {
        // 1) PowerShell tarzı $env:VAR desteği
        string resolved = text;
        if (resolved.StartsWith("$env:", StringComparison.OrdinalIgnoreCase))
        {
            var varName = resolved.Substring(5); // "SAUCE_PASSWORD"
            var fromEnv = Environment.GetEnvironmentVariable(varName);
            if (!string.IsNullOrEmpty(fromEnv))
                resolved = fromEnv;
        }

        // 2) %VAR% veya ${VAR} kalıplarını çöz
        resolved = Environment.ExpandEnvironmentVariables(resolved);

        await L(selector).FillAsync(resolved);
    }

    // YENİ: URL parçasını bekle
    public async Task WaitForUrlContainsAsync(string fragment, int timeoutMs, CancellationToken ct)
    {
        if (_page == null) throw new InvalidOperationException("Page not initialized");
        await _page.WaitForURLAsync(new Regex(Regex.Escape(fragment)), new() { Timeout = timeoutMs });
    }

    // GÜNCELLE: Select – önce attached→visible bekle, sonra value→label dene, küçük retry ekle
    public async Task SelectAsync(LocatorSelector selector, string valueOrLabel, CancellationToken ct)
    {
        var loc = L(selector);
        // 1) element DOM’a eklensin
        await loc.WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 10_000 });
        // 2) görünür olsun
        await loc.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });

        // 3) value → label dene; ufak retry
        for (int i = 0; i < 2; i++)
        {
            var selected = await loc.SelectOptionAsync(new[] { valueOrLabel });
            if (selected.Count > 0) return;

            await loc.SelectOptionAsync(new SelectOptionValue { Label = valueOrLabel });
            // başarı sağlanamasa bile bir kez küçük bekleme yap
            await Task.Delay(300);
        }
    }

    private static AriaRole ParseRole(string role)
    {
        switch (role.Trim().ToLowerInvariant())
        {
            case "link": return AriaRole.Link;
            case "button": return AriaRole.Button;
            case "textbox": return AriaRole.Textbox;
            case "combobox": return AriaRole.Combobox;
            case "checkbox": return AriaRole.Checkbox;
            case "radio": return AriaRole.Radio;
            case "option": return AriaRole.Option;
            case "menuitem": return AriaRole.Menuitem;
            default: return AriaRole.Button;
        }
    }

    public async Task WaitForVisibleAsync(LocatorSelector selector, int timeoutMs, CancellationToken ct)
        => await L(selector).WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = timeoutMs });

    public Task<string> CurrentUrlAsync(CancellationToken ct)
        => Task.FromResult(_page!.Url);

    public async Task<byte[]> ScreenshotAsync(string label, CancellationToken ct)
        => await _page!.ScreenshotAsync(new() { FullPage = true });

    // 🔧 YENİ: DOM snapshot helper
    public async Task<string> DumpDomSnapshotAsync(CancellationToken ct)
    {
        if (_page == null) throw new InvalidOperationException("Page not initialized");

        var elements = await _page.EvaluateAsync<object>(@"
            () => {
              const els = Array.from(document.querySelectorAll('input, button, a, [data-test]'));
              return els.map(el => ({
                tag: el.tagName.toLowerCase(),
                role: el.getAttribute('role') || '',
                name: el.getAttribute('name') || '',
                placeholder: el.getAttribute('placeholder') || '',
                dataTest: el.getAttribute('data-test') || '',
                text: el.innerText?.trim() || ''
              }));
            }
            ");

        return JsonSerializer.Serialize(elements, new JsonSerializerOptions
        {
            WriteIndented = true
        });
    }

    public async ValueTask DisposeAsync()
    {
        await _page?.Context?.CloseAsync()!;
        await _browser?.CloseAsync()!;
        _pw?.Dispose();
    }
}
