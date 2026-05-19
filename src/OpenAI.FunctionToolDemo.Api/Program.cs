using System.Text.Json;
using System.Text.Json.Serialization;
using OpenAI.FunctionToolDemo.Api.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "OpenAI.FunctionToolDemo.Api"
}));

app.MapPost("/tools/shipping-quote", (ShippingQuoteRequest _) =>
    Results.StatusCode(StatusCodes.Status501NotImplemented));

app.Run();
