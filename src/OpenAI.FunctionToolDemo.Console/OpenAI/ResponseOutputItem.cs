using System.Text.Json;

namespace OpenAI.FunctionToolDemo.Console.OpenAI;

internal sealed record ResponseOutputItem(
    string Type,
    string? Id,
    string? CallId,
    string? Name,
    string? Arguments,
    JsonElement RawJson)
{
    public IReadOnlyList<string> GetOutputTextFragments()
    {
        if (!string.Equals(Type, "message", StringComparison.Ordinal))
        {
            return [];
        }

        if (!RawJson.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var fragments = new List<string>();

        foreach (var item in content.EnumerateArray())
        {
            if (!item.TryGetProperty("type", out var typeElement) ||
                !string.Equals(typeElement.GetString(), "output_text", StringComparison.Ordinal))
            {
                continue;
            }

            if (item.TryGetProperty("text", out var textElement) &&
                textElement.ValueKind == JsonValueKind.String &&
                textElement.GetString() is { Length: > 0 } text)
            {
                fragments.Add(text);
            }
        }

        return fragments;
    }
}
