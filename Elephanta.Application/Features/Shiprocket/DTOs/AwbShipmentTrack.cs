using System.Text.Json;
using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class AwbShipmentTrack
{
    [JsonPropertyName("id")]
    public long? Id { get; set; }

    [JsonPropertyName("awb_code")]
    public string? AwbCode { get; set; }

    [JsonPropertyName("courier_company_id")]
    public int? CourierCompanyId { get; set; }

    [JsonPropertyName("shipment_id")]
    public long? ShipmentId { get; set; }

    [JsonPropertyName("order_id")]
    public long? OrderId { get; set; }

    [JsonPropertyName("pickup_date")]
    public string? PickupDate { get; set; }

    [JsonPropertyName("delivered_date")]
    public string? DeliveredDate { get; set; }

    [JsonPropertyName("weight")]
    public string? Weight { get; set; }

    [JsonPropertyName("packages")]
    public int? Packages { get; set; }

    [JsonPropertyName("current_status")]
    public string? CurrentStatus { get; set; }

    [JsonPropertyName("delivered_to")]
    public string? DeliveredTo { get; set; }

    [JsonPropertyName("destination")]
    public string? Destination { get; set; }

    [JsonPropertyName("consignee_name")]
    public string? ConsigneeName { get; set; }

    [JsonPropertyName("origin")]
    public string? Origin { get; set; }

    [JsonPropertyName("courier_agent_details")]
    public JsonElement? CourierAgentDetails { get; set; }

    [JsonPropertyName("courier_name")]
    public string? CourierName { get; set; }

    [JsonPropertyName("edd")]
    public string? EstimatedDeliveryDate { get; set; }

    [JsonPropertyName("pod")]
    public string? ProofOfDelivery { get; set; }

    [JsonPropertyName("pod_status")]
    public string? ProofOfDeliveryStatus { get; set; }
}
