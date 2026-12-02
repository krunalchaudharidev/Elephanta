using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class RequestShipmentPickupGeneratedDate
{
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    [JsonPropertyName("timezone_type")]
    public int? TimezoneType { get; set; }

    [JsonPropertyName("timezone")]
    public string? Timezone { get; set; }
}
