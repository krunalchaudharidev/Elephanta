using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class AwbTrackingActivity
{
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("activity")]
    public string? Activity { get; set; }

    [JsonPropertyName("location")]
    public string? Location { get; set; }

    [JsonPropertyName("sr-status")]
    public string? ShiprocketStatus { get; set; }

    [JsonPropertyName("sr-status-label")]
    public string? ShiprocketStatusLabel { get; set; }
}
