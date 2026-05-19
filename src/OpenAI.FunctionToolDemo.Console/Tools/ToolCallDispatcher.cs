using System.Text.Json;
using OpenAI.FunctionToolDemo.Api.Contracts;
using OpenAI.FunctionToolDemo.Console.OpenAI;

namespace OpenAI.FunctionToolDemo.Console.Tools;

internal sealed class ToolCallDispatcher
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ShippingQuoteToolClient _shippingQuoteToolClient;

    public ToolCallDispatcher(ShippingQuoteToolClient shippingQuoteToolClient)
    {
        _shippingQuoteToolClient = shippingQuoteToolClient;
    }

    public async Task<string> DispatchAsync(ResponseOutputItem functionCall, CancellationToken cancellationToken)
    {
        if (!string.Equals(functionCall.Name, "get_shipping_quote", StringComparison.Ordinal))
        {
            return SerializeError(new
            {
                error = "Unknown function.",
                functionName = functionCall.Name ?? string.Empty
            });
        }

        ShippingQuoteRequest? request;

        try
        {
            request = JsonSerializer.Deserialize<ShippingQuoteRequest>(functionCall.Arguments ?? string.Empty, SerializerOptions);
        }
        catch (JsonException)
        {
            return SerializeError(new
            {
                error = "Invalid function arguments.",
                details = "Could not parse arguments as JSON."
            });
        }

        if (request is null)
        {
            return SerializeError(new
            {
                error = "Invalid function arguments.",
                details = "Could not parse arguments as JSON."
            });
        }

        return await _shippingQuoteToolClient.GetShippingQuoteAsync(request, cancellationToken);
    }

    private static string SerializeError(object payload) =>
        JsonSerializer.Serialize(payload, SerializerOptions);
}
