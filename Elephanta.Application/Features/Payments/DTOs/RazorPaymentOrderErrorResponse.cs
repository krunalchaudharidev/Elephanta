using System.Text.Json;
using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Payments.DTOs;

public sealed class RazorPaymentOrderErrorResponse
{
    [JsonPropertyName("error")]
    public RazorPaymentOrderErrorDetails? Error { get; init; }
}

public sealed class RazorPaymentOrderErrorDetails
{
    [JsonPropertyName("code")]
    public string? Code { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("source")]
    public string? Source { get; init; }

    [JsonPropertyName("step")]
    public string? Step { get; init; }

    [JsonPropertyName("reason")]
    public string? Reason { get; init; }

    [JsonPropertyName("metadata")]
    public Dictionary<string, JsonElement> Metadata { get; init; } = new();

    [JsonPropertyName("field")]
    public string? Field { get; init; }
}
