using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class GenerateInvoiceResponse
{
    [JsonPropertyName("is_invoice_created")]
    public bool IsInvoiceCreated { get; set; }

    [JsonPropertyName("invoice_url")]
    public string? InvoiceUrl { get; set; }

    [JsonPropertyName("not_created")]
    public List<long> NotCreated { get; set; } = [];
}
