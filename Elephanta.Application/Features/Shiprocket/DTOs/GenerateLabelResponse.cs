using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class GenerateLabelResponse
{
    [JsonPropertyName("label_created")]
    public int? LabelCreated { get; set; }

    [JsonPropertyName("label_url")]
    public string? LabelUrl { get; set; }

    [JsonPropertyName("response")]
    public string? Response { get; set; }

    [JsonPropertyName("not_created")]
    public List<long> NotCreated { get; set; } = [];
}
