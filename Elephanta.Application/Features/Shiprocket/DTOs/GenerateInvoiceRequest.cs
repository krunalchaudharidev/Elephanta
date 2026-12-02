using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class GenerateInvoiceRequest
{
    [JsonPropertyName("ids")]
    [Required]
    [MinLength(1)]
    public List<long> Ids { get; set; } = [];
}
