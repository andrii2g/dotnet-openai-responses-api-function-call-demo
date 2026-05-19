using OpenAI.FunctionToolDemo.Console.Configuration;
using OpenAI.FunctionToolDemo.Console.OpenAI;
using OpenAI.FunctionToolDemo.Console.Tools;

try
{
    var options = DemoOptions.FromEnvironment();
    using var cancellationSource = new CancellationTokenSource();
    using var openAiHttpClient = new HttpClient();
    using var toolApiHttpClient = new HttpClient();

    var responsesClient = new ResponsesClient(openAiHttpClient, options.OpenAiApiKey);
    var shippingQuoteToolClient = new ShippingQuoteToolClient(toolApiHttpClient, options.ToolApiBaseUrl);
    var dispatcher = new ToolCallDispatcher(shippingQuoteToolClient);

    var tools = BuildTools();
    const string prompt = "I need to send a 2.5 kg package from Lviv to Kyiv with express delivery. Please estimate the shipping quote and explain the result briefly.";

    Console.WriteLine("OpenAI Responses API Function Calling Demo");
    Console.WriteLine($"Model: {options.OpenAiModel}");
    Console.WriteLine($"Tool API: {options.ToolApiBaseUrl}");
    Console.WriteLine();
    Console.WriteLine("User request:");
    Console.WriteLine(prompt);
    Console.WriteLine();
    Console.WriteLine("Sending first Responses API request...");
    Console.WriteLine();

    var response = await responsesClient.CreateResponseAsync(
        new ResponsesRequest(
            Model: options.OpenAiModel,
            Input: new object[]
            {
                new
                {
                    role = "user",
                    content = prompt
                }
            },
            Tools: tools,
            ToolChoice: "auto",
            ParallelToolCalls: false,
            Store: true),
        cancellationSource.Token);

    for (var round = 1; round <= 3; round++)
    {
        PrintFunctionCallWarnings(response);

        var functionCalls = ResponsesClient.GetFunctionCalls(response);
        if (functionCalls.Count == 0)
        {
            var finalText = ResponsesClient.ExtractText(response);
            Console.WriteLine("Final answer:");
            Console.WriteLine(finalText);
            return;
        }

        var functionCallOutputItems = new List<object>();

        foreach (var functionCall in functionCalls)
        {
            Console.WriteLine("Function call requested:");
            Console.WriteLine($"- name: {functionCall.Name}");
            Console.WriteLine($"- call_id: {functionCall.CallId}");
            Console.WriteLine($"- arguments: {functionCall.Arguments}");
            Console.WriteLine();
            Console.WriteLine("Calling local tool endpoint:");
            Console.WriteLine($"POST {new Uri(options.ToolApiBaseUrl, "/tools/shipping-quote")}");
            Console.WriteLine();

            string toolResult;

            try
            {
                toolResult = await dispatcher.DispatchAsync(functionCall, cancellationSource.Token);
            }
            catch (HttpRequestException)
            {
                Console.WriteLine($"ERROR: Could not call local tool API at {options.ToolApiBaseUrl}.");
                Console.WriteLine("Make sure OpenAI.FunctionToolDemo.Api is running.");
                Environment.ExitCode = 1;
                return;
            }

            Console.WriteLine("Tool result:");
            Console.WriteLine(toolResult);
            Console.WriteLine();

            functionCallOutputItems.Add(new
            {
                type = "function_call_output",
                call_id = functionCall.CallId,
                output = toolResult
            });
        }

        Console.WriteLine("Sending function_call_output back to OpenAI using previous_response_id...");
        Console.WriteLine();

        response = await responsesClient.CreateResponseAsync(
            new ResponsesRequest(
                Model: options.OpenAiModel,
                Input: functionCallOutputItems,
                Tools: tools,
                ToolChoice: "auto",
                ParallelToolCalls: false,
                Store: true,
                PreviousResponseId: response.Id),
            cancellationSource.Token);
    }

    Console.WriteLine("ERROR: Tool loop exceeded the demo limit of 3 rounds.");
    Environment.ExitCode = 1;
}
catch (InvalidOperationException ex) when (string.Equals(ex.Message, "OPENAI_API_KEY environment variable is required.", StringComparison.Ordinal))
{
    Console.WriteLine("ERROR: OPENAI_API_KEY environment variable is required.");
    Environment.ExitCode = 1;
}
catch (ResponsesClient.OpenAiApiException ex)
{
    Console.WriteLine("ERROR: OpenAI Responses API request failed.");
    Console.WriteLine($"Status: {(int)ex.StatusCode}");
    Console.WriteLine("Body:");
    Console.WriteLine(ex.ResponseBody);
    Environment.ExitCode = 1;
}

static IReadOnlyList<FunctionToolDefinition> BuildTools()
{
    return
    [
        new FunctionToolDefinition(
            Type: "function",
            Name: "get_shipping_quote",
            Description: "Gets a deterministic demo shipping quote from the local Minimal API.",
            Strict: true,
            Parameters: new FunctionToolParameters(
                Type: "object",
                Properties: new Dictionary<string, FunctionToolProperty>
                {
                    ["originCity"] = new("string", "Origin city, for example Lviv."),
                    ["destinationCity"] = new("string", "Destination city, for example Kyiv."),
                    ["weightKg"] = new("number", "Package weight in kilograms. Must be greater than 0 and less than or equal to 30."),
                    ["speed"] = new("string", "Shipping speed.", ["Standard", "Express"])
                },
                Required: ["originCity", "destinationCity", "weightKg", "speed"],
                AdditionalProperties: false))
    ];
}

static void PrintFunctionCallWarnings(ResponsesResponse response)
{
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
            Console.WriteLine("WARNING: Ignoring function_call item with missing required fields.");
        }
    }
}
