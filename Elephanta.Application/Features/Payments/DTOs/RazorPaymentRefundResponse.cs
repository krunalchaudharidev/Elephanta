using System.Text.Json.Serialization;
using System.Text.Json;

namespace Elephanta.Application.Features.Payments.DTOs;

public sealed class RazorPaymentRefundResponse
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("entity")]
    public string? Entity { get; set; }

    [JsonPropertyName("payment_id")]
    public string PaymentId { get; set; } = string.Empty;

    [JsonPropertyName("amount")]
    public long Amount { get; set; }

    [JsonPropertyName("base_amount")]
    public long? BaseAmount { get; set; }

    [JsonPropertyName("currency")]
    public string? Currency { get; set; }

    [JsonPropertyName("notes")]
    public JsonElement? Notes { get; set; }

    [JsonPropertyName("receipt")]
    public string? Receipt { get; set; }

    [JsonPropertyName("acquirer_data")]
    public RazorPaymentRefundAcquirerData? AcquirerData { get; set; }

    [JsonPropertyName("created_at")]
    public long? CreatedAt { get; set; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("speed_processed")]
    public string? SpeedProcessed { get; set; }

    [JsonPropertyName("speed_requested")]
    public string? SpeedRequested { get; set; }
}

public sealed class RazorPaymentRefundAcquirerData
{
    [JsonPropertyName("arn")]
    public string? Arn { get; set; }
}
