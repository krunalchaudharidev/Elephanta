using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class CreateReturnOrderResponse
{
    [JsonPropertyName("order_id")]
    public long? OrderId { get; set; }

    [JsonPropertyName("shipment_id")]
    public long? ShipmentId { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("status_code")]
    public int? StatusCode { get; set; }

    [JsonPropertyName("company_name")]
    public string? CompanyName { get; set; }

    [JsonPropertyName("awb_code")]
    public string? AwbCode { get; set; }
}
