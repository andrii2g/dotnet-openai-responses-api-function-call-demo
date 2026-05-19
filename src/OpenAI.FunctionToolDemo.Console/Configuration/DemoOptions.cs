namespace OpenAI.FunctionToolDemo.Console.Configuration;

internal sealed record DemoOptions(
    string OpenAiApiKey,
    string OpenAiModel,
    Uri ToolApiBaseUrl)
{
    public static DemoOptions FromEnvironment()
    {
        var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        var model = Environment.GetEnvironmentVariable("OPENAI_MODEL");
        var toolApiBaseUrl = Environment.GetEnvironmentVariable("TOOL_API_BASE_URL");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("OPENAI_API_KEY environment variable is required.");
        }

        return new DemoOptions(
            apiKey,
            string.IsNullOrWhiteSpace(model) ? "gpt-5" : model,
            new Uri(string.IsNullOrWhiteSpace(toolApiBaseUrl) ? "http://localhost:5288" : toolApiBaseUrl));
    }
}
