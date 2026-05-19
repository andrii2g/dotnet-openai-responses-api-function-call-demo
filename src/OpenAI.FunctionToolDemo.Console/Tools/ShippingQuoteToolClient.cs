using System.Text;
using System.Text.Json;
using OpenAI.FunctionToolDemo.Api.Contracts;

namespace OpenAI.FunctionToolDemo.Console.Tools;

internal sealed class ShippingQuoteToolClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly HttpClient _httpClient;
    private readonly Uri _toolApiBaseUrl;

    public ShippingQuoteToolClient(HttpClient httpClient, Uri toolApiBaseUrl)
    {
        _httpClient = httpClient;
        _toolApiBaseUrl = toolApiBaseUrl;
    }

    public async Task<string> GetShippingQuoteAsync(
        ShippingQuoteRequest request,
        CancellationToken cancellationToken)
    {
        var endpoint = new Uri(_toolApiBaseUrl, "/tools/shipping-quote");
        var requestJson = JsonSerializer.Serialize(request, SerializerOptions);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(requestJson, Encoding.UTF8, "application/json")
        };

        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }
}
