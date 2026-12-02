using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class RequestShipmentPickupDetails
{
    [JsonPropertyName("pickup_scheduled_date")]
    public string? PickupScheduledDate { get; set; }

    [JsonPropertyName("pickup_token_number")]
    public string? PickupTokenNumber { get; set; }

    [JsonPropertyName("status")]
    public int? Status { get; set; }

    [JsonPropertyName("others")]
    public string? Others { get; set; }

    [JsonPropertyName("pickup_generated_date")]
    public RequestShipmentPickupGeneratedDate? PickupGeneratedDate { get; set; }

    [JsonPropertyName("data")]
    public string? Data { get; set; }
}
