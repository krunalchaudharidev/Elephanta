using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class GenerateLabelRequest
{
    [JsonPropertyName("shipment_id")]
    [Required]
    [MinLength(1)]
    public List<long> ShipmentIds { get; set; } = [];
}
