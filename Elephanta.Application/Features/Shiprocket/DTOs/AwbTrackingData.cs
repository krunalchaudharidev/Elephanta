using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class AwbTrackingData
{
    [JsonPropertyName("track_status")]
    public int? TrackStatus { get; set; }

    [JsonPropertyName("shipment_status")]
    public int? ShipmentStatus { get; set; }

    [JsonPropertyName("shipment_track")]
    public List<AwbShipmentTrack>? ShipmentTrack { get; set; }

    [JsonPropertyName("shipment_track_activities")]
    public List<AwbTrackingActivity>? ShipmentTrackActivities { get; set; }

    [JsonPropertyName("track_url")]
    public string? TrackUrl { get; set; }

    [JsonPropertyName("etd")]
    public string? Etd { get; set; }

    [JsonPropertyName("qc_response")]
    public AwbTrackingQcResponse? QcResponse { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }
}
