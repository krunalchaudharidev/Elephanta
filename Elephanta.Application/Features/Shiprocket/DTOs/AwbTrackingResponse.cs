using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class AwbTrackingResponse
{
    [JsonPropertyName("tracking_data")]
    public AwbTrackingData? TrackingData { get; set; }
}
