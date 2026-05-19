using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace OpenAI.FunctionToolDemo.Console.OpenAI;

internal sealed class ResponsesClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public ResponsesClient(HttpClient httpClient, string apiKey)
    {
        _httpClient = httpClient;
        _apiKey = apiKey;
    }

    public async Task<ResponsesResponse> CreateResponseAsync(
        ResponsesRequest request,
        CancellationToken cancellationToken)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/responses");
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

        var requestJson = JsonSerializer.Serialize(request, SerializerOptions);
        httpRequest.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new OpenAiApiException(response.StatusCode, responseBody);
        }

        return ParseResponse(responseBody);
    }

    public static string ExtractText(ResponsesResponse response)
    {
        var fragments = response.Output
            .SelectMany(item => item.GetOutputTextFragments())
            .ToList();

        return string.Concat(fragments);
    }

    public static IReadOnlyList<ResponseOutputItem> GetFunctionCalls(ResponsesResponse response)
    {
        var items = new List<ResponseOutputItem>();

        foreach (var item in response.Output)
        {
            if (!string.Equals(item.Type, "function_call", StringComparison.Ordinal))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.Id) ||
                string.IsNullOrWhiteSpace(item.CallId) ||
                string.IsNullOrWhiteSpace(item.Name) ||
                string.IsNullOrWhiteSpace(item.Arguments))
            {
                continue;
            }

            items.Add(item);
        }

        return items;
    }

    private static ResponsesResponse ParseResponse(string responseBody)
    {
        using var document = JsonDocument.Parse(responseBody);
        var root = document.RootElement;

        var id = root.TryGetProperty("id", out var idElement) && idElement.ValueKind == JsonValueKind.String
            ? idElement.GetString()
            : null;

        if (string.IsNullOrWhiteSpace(id))
        {
            throw new InvalidOperationException("OpenAI response did not include an id.");
        }

        var output = new List<ResponseOutputItem>();

        if (root.TryGetProperty("output", out var outputElement) && outputElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in outputElement.EnumerateArray())
            {
                output.Add(ParseOutputItem(item));
            }
        }

        return new ResponsesResponse(id, output);
    }

    private static ResponseOutputItem ParseOutputItem(JsonElement item)
    {
        return new ResponseOutputItem(
            Type: GetString(item, "type") ?? string.Empty,
            Id: GetString(item, "id"),
            CallId: GetString(item, "call_id"),
            Name: GetString(item, "name"),
            Arguments: GetString(item, "arguments"),
            RawJson: item.Clone());
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return property.GetString();
    }

    internal sealed class OpenAiApiException : Exception
    {
        public OpenAiApiException(System.Net.HttpStatusCode statusCode, string responseBody)
            : base($"OpenAI Responses API request failed with status {(int)statusCode}.")
        {
            StatusCode = statusCode;
            ResponseBody = responseBody;
        }

        public System.Net.HttpStatusCode StatusCode { get; }

        public string ResponseBody { get; }
    }
}
