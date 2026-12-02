using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class GenerateAwbResponseData
{
    [JsonPropertyName("data")]
    public GenerateAwbShipmentData? Data { get; set; }
}
