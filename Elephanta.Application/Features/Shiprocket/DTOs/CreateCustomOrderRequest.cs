using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class CreateCustomOrderRequest
{
    [JsonPropertyName("order_id")]
    [Required]
    [StringLength(50)]
    public string OrderId { get; set; } = string.Empty;

    [JsonPropertyName("order_date")]
    [Required]
    public string OrderDate { get; set; } = string.Empty;

    [JsonPropertyName("pickup_location")]
    [Required]
    public string PickupLocation { get; set; } = string.Empty;

    [JsonPropertyName("comment")]
    public string? Comment { get; set; }

    [JsonPropertyName("reseller_name")]
    public string? ResellerName { get; set; }

    [JsonPropertyName("company_name")]
    public string? CompanyName { get; set; }

    [JsonPropertyName("billing_customer_name")]
    [Required]
    public string BillingCustomerName { get; set; } = string.Empty;

    [JsonPropertyName("billing_last_name")]
    public string? BillingLastName { get; set; }

    [JsonPropertyName("billing_address")]
    [Required]
    public string BillingAddress { get; set; } = string.Empty;

    [JsonPropertyName("billing_address_2")]
    public string? BillingAddress2 { get; set; }

    [JsonPropertyName("billing_isd_code")]
    public string? BillingIsdCode { get; set; }

    [JsonPropertyName("billing_city")]
    [Required]
    [StringLength(30)]
    public string BillingCity { get; set; } = string.Empty;

    [JsonPropertyName("billing_pincode")]
    [Required]
    public int? BillingPincode { get; set; }

    [JsonPropertyName("billing_state")]
    [Required]
    public string BillingState { get; set; } = string.Empty;

    [JsonPropertyName("billing_country")]
    [Required]
    public string BillingCountry { get; set; } = string.Empty;

    [JsonPropertyName("billing_email")]
    [Required]
    [EmailAddress]
    public string BillingEmail { get; set; } = string.Empty;

    [JsonPropertyName("billing_phone")]
    [Required]
    public long? BillingPhone { get; set; }

    [JsonPropertyName("billing_alternate_phone")]
    public long? BillingAlternatePhone { get; set; }

    [JsonPropertyName("shipping_is_billing")]
    [Required]
    public bool? ShippingIsBilling { get; set; }

    [JsonPropertyName("shipping_customer_name")]
    public string? ShippingCustomerName { get; set; }

    [JsonPropertyName("shipping_last_name")]
    public string? ShippingLastName { get; set; }

    [JsonPropertyName("shipping_address")]
    public string? ShippingAddress { get; set; }

    [JsonPropertyName("shipping_address_2")]
    public string? ShippingAddress2 { get; set; }

    [JsonPropertyName("shipping_city")]
    public string? ShippingCity { get; set; }

    [JsonPropertyName("shipping_pincode")]
    public int? ShippingPincode { get; set; }

    [JsonPropertyName("shipping_country")]
    public string? ShippingCountry { get; set; }

    [JsonPropertyName("shipping_state")]
    public string? ShippingState { get; set; }

    [JsonPropertyName("shipping_email")]
    public string? ShippingEmail { get; set; }

    [JsonPropertyName("shipping_phone")]
    public long? ShippingPhone { get; set; }

    [JsonPropertyName("order_items")]
    [Required]
    [MinLength(1)]
    public List<CreateCustomOrderItemRequest> OrderItems { get; set; } = [];

    [JsonPropertyName("payment_method")]
    [Required]
    public string PaymentMethod { get; set; } = string.Empty;

    [JsonPropertyName("shipping_charges")]
    public int? ShippingCharges { get; set; }

    [JsonPropertyName("giftwrap_charges")]
    public int? GiftwrapCharges { get; set; }

    [JsonPropertyName("transaction_charges")]
    public int? TransactionCharges { get; set; }

    [JsonPropertyName("total_discount")]
    public int? TotalDiscount { get; set; }

    [JsonPropertyName("sub_total")]
    [Required]
    public int? SubTotal { get; set; }

    [JsonPropertyName("length")]
    [Required]
    public decimal? Length { get; set; }

    [JsonPropertyName("breadth")]
    [Required]
    public decimal? Breadth { get; set; }

    [JsonPropertyName("height")]
    [Required]
    public decimal? Height { get; set; }

    [JsonPropertyName("weight")]
    [Required]
    public decimal? Weight { get; set; }

    [JsonPropertyName("ewaybill_no")]
    public string? EwaybillNo { get; set; }

    [JsonPropertyName("customer_gstin")]
    public string? CustomerGstin { get; set; }

    [JsonPropertyName("invoice_number")]
    public string? InvoiceNumber { get; set; }

    [JsonPropertyName("order_type")]
    public string? OrderType { get; set; }

    [JsonPropertyName("channel_id")]
    public int? ChannelId { get; set; }

    [JsonPropertyName("longitude")]
    public decimal? Longitude { get; set; }

    [JsonPropertyName("latitude")]
    public decimal? Latitude { get; set; }

    [JsonPropertyName("checkout_shipping_method")]
    public string? CheckoutShippingMethod { get; set; }

    [JsonPropertyName("what3words_address")]
    public string? What3WordsAddress { get; set; }

    [JsonPropertyName("is_insurance_opt")]
    public bool? IsInsuranceOpt { get; set; }

    [JsonPropertyName("is_document")]
    public int? IsDocument { get; set; }

    [JsonPropertyName("order_tag")]
    public string? OrderTag { get; set; }
}
