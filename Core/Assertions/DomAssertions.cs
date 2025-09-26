using System.Text.RegularExpressions;
using Core.Drivers;


namespace Core.Execution;


public static class DomAssertions
{
    // very small parser to support two simple YAML assertions without AI
    public static async Task SimpleAsync(string assertion, IUiAutomation ui, CancellationToken ct)
    {
        if (assertion.StartsWith("URL should contain ", StringComparison.OrdinalIgnoreCase))
        {
            var expected = assertion.Substring("URL should contain ".Length).Trim('"', '\'');
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10); // 10sn bekle

            while (DateTime.UtcNow < deadline)
            {
                var url = await ui.CurrentUrlAsync(ct);
                if (url.Contains(expected, StringComparison.OrdinalIgnoreCase))
                    return; // geçti
                await Task.Delay(250, ct); // kısa bekleme
            }

            // son kontrol ve hata
            var finalUrl = await ui.CurrentUrlAsync(ct);
            throw new Exception($"URL assertion failed. Expected to contain '{expected}', actual '{finalUrl}'");
        }

        if (assertion.StartsWith("Expect to see text ", StringComparison.OrdinalIgnoreCase))
        {
            // TODO: istersen burada GetByText ile hızlı doğrulama ekleyebiliriz
            return;
        }
    }

}