using System.Text.Json;

namespace Core.Utils;

public static class JsonValidator
{
    public static bool IsValidJson(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return false;

        try
        {
            JsonDocument.Parse(input);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
