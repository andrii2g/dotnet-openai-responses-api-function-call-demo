using Microsoft.Extensions.Configuration;

namespace OpenAI.FunctionToolDemo.Console.Configuration;

internal sealed record DemoOptions(
    string OpenAiApiKey,
    string OpenAiModel,
    Uri ToolApiBaseUrl)
{
    public static DemoOptions FromEnvironment()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
            .AddUserSecrets<DemoOptions>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var apiKey = configuration["OPENAI_API_KEY"] ?? configuration["OpenAI:ApiKey"];
        var model = configuration["OPENAI_MODEL"] ?? configuration["OpenAI:Model"] ?? "gpt-5";
        var toolApiBaseUrl = configuration["TOOL_API_BASE_URL"] ?? configuration["OpenAI:ToolApiBaseUrl"] ?? "http://localhost:5288";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("OPENAI_API_KEY environment variable is required.");
        }

        return new DemoOptions(
            apiKey,
            model,
            new Uri(toolApiBaseUrl));
    }
}
