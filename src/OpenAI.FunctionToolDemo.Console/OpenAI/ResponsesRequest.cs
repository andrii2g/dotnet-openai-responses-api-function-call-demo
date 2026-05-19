using System.Text.Json.Serialization;

namespace OpenAI.FunctionToolDemo.Console.OpenAI;

internal sealed record ResponsesRequest(
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("input")] object Input,
    [property: JsonPropertyName("tools")] IReadOnlyList<FunctionToolDefinition> Tools,
    [property: JsonPropertyName("tool_choice")] string ToolChoice,
    [property: JsonPropertyName("parallel_tool_calls")] bool ParallelToolCalls,
    [property: JsonPropertyName("store")] bool Store,
    [property: JsonPropertyName("previous_response_id")] string? PreviousResponseId = null);
