using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class GenerateAwbRequest
{
    [JsonPropertyName("shipment_id")]
    [Required]
    public long? ShipmentId { get; set; }

    [JsonPropertyName("courier_id")]
    public int? CourierId { get; set; }

    [JsonPropertyName("is_return")]
    public int? IsReturn { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }
}
