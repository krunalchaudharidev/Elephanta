using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Payments.DTOs;

public sealed record RazorPaymentOrderRequest(
    [property: JsonPropertyName("amount")] long Amount,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("receipt")] string Receipt,
    [property: JsonPropertyName("notes")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<string, string?>? Notes = null);
