using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class GenerateTokenResponse
{
    [JsonPropertyName("token")]
    public string? Token { get; set; }
}
