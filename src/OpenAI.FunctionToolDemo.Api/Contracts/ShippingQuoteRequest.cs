namespace OpenAI.FunctionToolDemo.Api.Contracts;

public sealed record ShippingQuoteRequest(
    string? OriginCity,
    string? DestinationCity,
    decimal WeightKg,
    string? Speed);
