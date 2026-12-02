using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class AwbTrackingQcResponse
{
    [JsonPropertyName("qc_image")]
    public string? QcImage { get; set; }

    [JsonPropertyName("qc_failed_reason")]
    public string? QcFailedReason { get; set; }
}
