namespace OpenAI.FunctionToolDemo.Console.OpenAI;

internal sealed record ResponsesResponse(
    string Id,
    IReadOnlyList<ResponseOutputItem> Output);
