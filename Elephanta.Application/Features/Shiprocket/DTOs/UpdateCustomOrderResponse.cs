using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class UpdateCustomOrderResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("partially_update")]
    public bool PartiallyUpdated { get; set; }

    [JsonPropertyName("not_updated_fields")]
    public string? NotUpdatedFields { get; set; }

    [JsonPropertyName("order_id")]
    public long? OrderId { get; set; }

    [JsonPropertyName("shipment_id")]
    public long? ShipmentId { get; set; }

    [JsonPropertyName("new_order_status")]
    public string? NewOrderStatus { get; set; }

    [JsonPropertyName("old_order_status")]
    public int? OldOrderStatus { get; set; }

    [JsonPropertyName("awb_code")]
    public string? AwbCode { get; set; }

    [JsonPropertyName("courier_company_id")]
    public string? CourierCompanyId { get; set; }

    [JsonPropertyName("courier_name")]
    public string? CourierName { get; set; }
}
