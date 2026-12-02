using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class CancelShipmentRequest
{
    [JsonPropertyName("awbs")]
    [Required]
    [MinLength(1)]
    public List<string> Awbs { get; set; } = [];
}
