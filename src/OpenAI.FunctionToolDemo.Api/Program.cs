using System.Text.Json;
using System.Text.Json.Serialization;
using System.Globalization;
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

app.MapPost("/tools/shipping-quote", (ShippingQuoteRequest request) =>
{
    var errors = Validate(request, out var speed);

    if (errors.Count > 0)
    {
        return Results.BadRequest(new
        {
            error = "Validation failed.",
            details = errors
        });
    }

    var response = CalculateQuote(request, speed);
    return Results.Ok(response);
});

app.Run();

static List<string> Validate(ShippingQuoteRequest request, out ShippingSpeed parsedSpeed)
{
    parsedSpeed = default;
    var errors = new List<string>();

    if (string.IsNullOrWhiteSpace(request.OriginCity))
    {
        errors.Add("OriginCity is required.");
    }

    if (string.IsNullOrWhiteSpace(request.DestinationCity))
    {
        errors.Add("DestinationCity is required.");
    }

    if (request.WeightKg <= 0)
    {
        errors.Add("WeightKg must be greater than 0.");
    }

    if (request.WeightKg > 30)
    {
        errors.Add("WeightKg must be less than or equal to 30.");
    }

    if (string.IsNullOrWhiteSpace(request.Speed) ||
        !Enum.TryParse<ShippingSpeed>(request.Speed, ignoreCase: true, out parsedSpeed) ||
        !Enum.IsDefined(parsedSpeed))
    {
        errors.Add("Speed must be Standard or Express.");
    }

    return errors;
}

static ShippingQuoteResponse CalculateQuote(ShippingQuoteRequest request, ShippingSpeed speed)
{
    const decimal basePrice = 60.00m;
    var weightPrice = RoundMoney(request.WeightKg * 12.00m);
    var speedSurcharge = speed == ShippingSpeed.Express ? 45.00m : 0.00m;
    speedSurcharge = RoundMoney(speedSurcharge);

    var estimatedDays = speed == ShippingSpeed.Express ? 1 : 3;

    if (string.Equals(request.OriginCity, request.DestinationCity, StringComparison.OrdinalIgnoreCase))
    {
        estimatedDays = 1;
    }

    var totalPrice = RoundMoney(basePrice + weightPrice + speedSurcharge);

    var explanation = speed == ShippingSpeed.Express
        ? FormattableString.Invariant($"Express delivery from {request.OriginCity} to {request.DestinationCity} for {request.WeightKg:0.0##} kg: base {basePrice:0.00} UAH + weight {weightPrice:0.00} UAH + express surcharge {speedSurcharge:0.00} UAH.")
        : FormattableString.Invariant($"Standard delivery from {request.OriginCity} to {request.DestinationCity} for {request.WeightKg:0.0##} kg: base {basePrice:0.00} UAH + weight {weightPrice:0.00} UAH.");

    return new ShippingQuoteResponse(
        request.OriginCity!,
        request.DestinationCity!,
        request.WeightKg,
        speed,
        basePrice,
        weightPrice,
        speedSurcharge,
        totalPrice,
        "UAH",
        estimatedDays,
        explanation);
}

static decimal RoundMoney(decimal value) =>
    decimal.Round(value, 2, MidpointRounding.AwayFromZero);
