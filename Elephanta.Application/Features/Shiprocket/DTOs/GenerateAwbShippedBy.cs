using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class GenerateAwbShippedBy
{
    [JsonPropertyName("shipper_company_name")]
    public string? ShipperCompanyName { get; set; }

    [JsonPropertyName("shipper_address_1")]
    public string? ShipperAddress1 { get; set; }

    [JsonPropertyName("shipper_address_2")]
    public string? ShipperAddress2 { get; set; }

    [JsonPropertyName("shipper_city")]
    public string? ShipperCity { get; set; }

    [JsonPropertyName("shipper_state")]
    public string? ShipperState { get; set; }

    [JsonPropertyName("shipper_country")]
    public string? ShipperCountry { get; set; }

    [JsonPropertyName("shipper_postcode")]
    public string? ShipperPostcode { get; set; }

    [JsonPropertyName("shipper_first_mile_activated")]
    public int? ShipperFirstMileActivated { get; set; }

    [JsonPropertyName("shipper_phone")]
    public string? ShipperPhone { get; set; }

    [JsonPropertyName("lat")]
    public string? Latitude { get; set; }

    [JsonPropertyName("long")]
    public string? Longitude { get; set; }

    [JsonPropertyName("shipper_email")]
    public string? ShipperEmail { get; set; }

    [JsonPropertyName("rto_company_name")]
    public string? RtoCompanyName { get; set; }

    [JsonPropertyName("rto_address_1")]
    public string? RtoAddress1 { get; set; }

    [JsonPropertyName("rto_address_2")]
    public string? RtoAddress2 { get; set; }

    [JsonPropertyName("rto_city")]
    public string? RtoCity { get; set; }

    [JsonPropertyName("rto_state")]
    public string? RtoState { get; set; }

    [JsonPropertyName("rto_country")]
    public string? RtoCountry { get; set; }

    [JsonPropertyName("rto_postcode")]
    public string? RtoPostcode { get; set; }

    [JsonPropertyName("rto_phone")]
    public string? RtoPhone { get; set; }

    [JsonPropertyName("rto_email")]
    public string? RtoEmail { get; set; }
}
