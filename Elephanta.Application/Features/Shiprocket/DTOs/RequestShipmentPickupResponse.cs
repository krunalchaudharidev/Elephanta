using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class RequestShipmentPickupResponse
{
    [JsonPropertyName("pickup_status")]
    public int? PickupStatus { get; set; }

    [JsonPropertyName("response")]
    public RequestShipmentPickupDetails? Response { get; set; }
}
