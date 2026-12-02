using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class CancelShipmentResponse
{
    [JsonPropertyName("message")]
    public string? Message { get; set; }
}
