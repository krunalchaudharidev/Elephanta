using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class GenerateAwbShipmentData
{
    [JsonPropertyName("courier_company_id")]
    public int? CourierCompanyId { get; set; }

    [JsonPropertyName("awb_code")]
    public string? AwbCode { get; set; }

    [JsonPropertyName("cod")]
    public int? Cod { get; set; }

    [JsonPropertyName("order_id")]
    public long? OrderId { get; set; }

    [JsonPropertyName("shipment_id")]
    public long? ShipmentId { get; set; }

    [JsonPropertyName("awb_code_status")]
    public int? AwbCodeStatus { get; set; }

    [JsonPropertyName("assigned_date_time")]
    public GenerateAwbAssignedDateTime? AssignedDateTime { get; set; }

    [JsonPropertyName("applied_weight")]
    public decimal? AppliedWeight { get; set; }

    [JsonPropertyName("company_id")]
    public int? CompanyId { get; set; }

    [JsonPropertyName("courier_name")]
    public string? CourierName { get; set; }

    [JsonPropertyName("child_courier_name")]
    public string? ChildCourierName { get; set; }

    [JsonPropertyName("pickup_scheduled_date")]
    public string? PickupScheduledDate { get; set; }

    [JsonPropertyName("routing_code")]
    public string? RoutingCode { get; set; }

    [JsonPropertyName("rto_routing_code")]
    public string? RtoRoutingCode { get; set; }

    [JsonPropertyName("invoice_no")]
    public string? InvoiceNo { get; set; }

    [JsonPropertyName("transporter_id")]
    public string? TransporterId { get; set; }

    [JsonPropertyName("transporter_name")]
    public string? TransporterName { get; set; }

    [JsonPropertyName("shipped_by")]
    public GenerateAwbShippedBy? ShippedBy { get; set; }
}
