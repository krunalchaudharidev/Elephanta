using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class GenerateAwbResponse
{
    [JsonPropertyName("awb_assign_status")]
    public int? AwbAssignStatus { get; set; }

    [JsonPropertyName("response")]
    public GenerateAwbResponseData? Response { get; set; }
}
