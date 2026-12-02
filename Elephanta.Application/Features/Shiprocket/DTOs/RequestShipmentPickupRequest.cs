using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class RequestShipmentPickupRequest
{
    [JsonPropertyName("shipment_id")]
    [Required]
    [MinLength(1)]
    public List<long> ShipmentIds { get; set; } = [];

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("pickup_date")]
    public List<DateOnly>? PickupDates { get; set; }
}
