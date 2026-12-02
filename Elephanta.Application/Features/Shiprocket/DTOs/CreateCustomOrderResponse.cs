using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class CreateCustomOrderResponse
{
    [JsonPropertyName("order_id")]
    public long? OrderId { get; set; }

    [JsonPropertyName("shipment_id")]
    public long? ShipmentId { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("status_code")]
    public int? StatusCode { get; set; }

    [JsonPropertyName("onboarding_completed_now")]
    public int? OnboardingCompletedNow { get; set; }

    [JsonPropertyName("awb_code")]
    public string? AwbCode { get; set; }

    [JsonPropertyName("courier_company_id")]
    public int? CourierCompanyId { get; set; }

    [JsonPropertyName("courier_name")]
    public string? CourierName { get; set; }
}
