using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class CreateCustomOrderItemRequest
{
    [JsonPropertyName("name")]
    [Required]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("sku")]
    [Required]
    public string Sku { get; set; } = string.Empty;

    [JsonPropertyName("units")]
    [Required]
    public int? Units { get; set; }

    [JsonPropertyName("selling_price")]
    [Required]
    public int? SellingPrice { get; set; }

    [JsonPropertyName("discount")]
    public int? Discount { get; set; }

    [JsonPropertyName("tax")]
    public int? Tax { get; set; }

    [JsonPropertyName("hsn")]
    public int? Hsn { get; set; }
}
