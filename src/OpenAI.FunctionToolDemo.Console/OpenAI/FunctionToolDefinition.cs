using System.Text.Json.Serialization;

namespace OpenAI.FunctionToolDemo.Console.OpenAI;

internal sealed record FunctionToolDefinition(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("strict")] bool Strict,
    [property: JsonPropertyName("parameters")] FunctionToolParameters Parameters);

internal sealed record FunctionToolParameters(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("properties")] IReadOnlyDictionary<string, FunctionToolProperty> Properties,
    [property: JsonPropertyName("required")] IReadOnlyList<string> Required,
    [property: JsonPropertyName("additionalProperties")] bool AdditionalProperties);

internal sealed record FunctionToolProperty(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("enum")] IReadOnlyList<string>? Enum = null);
