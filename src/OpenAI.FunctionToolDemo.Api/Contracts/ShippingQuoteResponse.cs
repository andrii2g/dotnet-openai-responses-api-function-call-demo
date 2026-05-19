namespace OpenAI.FunctionToolDemo.Api.Contracts;

public sealed record ShippingQuoteResponse(
    string OriginCity,
    string DestinationCity,
    decimal WeightKg,
    ShippingSpeed Speed,
    decimal BasePrice,
    decimal WeightPrice,
    decimal SpeedSurcharge,
    decimal TotalPrice,
    string Currency,
    int EstimatedDays,
    string Explanation);
