using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Payments.DTOs;

public sealed class RazorPaymentOrderResponse
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("entity")]
    public string Entity { get; init; } = string.Empty;

    [JsonPropertyName("amount")]
    public long Amount { get; init; }

    [JsonPropertyName("amount_paid")]
    public long AmountPaid { get; init; }

    [JsonPropertyName("amount_due")]
    public long AmountDue { get; init; }

    [JsonPropertyName("attempts")]
    public int Attempts { get; init; }

    [JsonPropertyName("created_at")]
    public long CreatedAt { get; init; }

    [JsonPropertyName("currency")]
    public string Currency { get; init; } = string.Empty;

    [JsonPropertyName("notes")]
    [JsonConverter(typeof(RazorPaymentOrderNotesConverter))]
    public Dictionary<string, string?> Notes { get; init; } = new();

    [JsonPropertyName("offer_id")]
    public string? OfferId { get; init; }

    [JsonPropertyName("receipt")]
    public string? Receipt { get; init; }

    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;
}
