using System.Text.Json;
using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class ShiprocketWebhookRequest
{
    [JsonPropertyName("awb")]
    public JsonElement Awb { get; set; }

    [JsonPropertyName("current_status")]
    public string? CurrentStatus { get; set; }

    [JsonPropertyName("order_id")]
    public string? OrderId { get; set; }

    [JsonPropertyName("current_timestamp")]
    public string? CurrentTimestamp { get; set; }

    [JsonPropertyName("etd")]
    public string? EstimatedDeliveryTime { get; set; }

    [JsonPropertyName("current_status_id")]
    public int? CurrentStatusId { get; set; }

    [JsonPropertyName("shipment_status")]
    public string? ShipmentStatus { get; set; }

    [JsonPropertyName("shipment_status_id")]
    public int? ShipmentStatusId { get; set; }

    [JsonPropertyName("channel_order_id")]
    public string? ChannelOrderId { get; set; }

    [JsonPropertyName("channel")]
    public string? Channel { get; set; }

    [JsonPropertyName("courier_name")]
    public string? CourierName { get; set; }

    [JsonPropertyName("scans")]
    public List<ShiprocketWebhookScan> Scans { get; set; } = [];
}

public sealed class ShiprocketWebhookScan
{
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    [JsonPropertyName("activity")]
    public string? Activity { get; set; }

    [JsonPropertyName("location")]
    public string? Location { get; set; }
}
