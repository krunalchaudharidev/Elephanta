using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class CreateReturnOrderRequest
{
    [JsonPropertyName("order_id")]
    public string OrderId { get; set; } = string.Empty;

    [JsonPropertyName("order_date")]
    public string OrderDate { get; set; } = string.Empty;

    [JsonPropertyName("return_reason")]
    public string ReturnReason { get; set; } = string.Empty;

    [JsonPropertyName("channel_id")]
    public int ChannelId { get; set; }

    [JsonPropertyName("pickup_customer_name")]
    public string PickupCustomerName { get; set; } = string.Empty;

    [JsonPropertyName("pickup_last_name")]
    public string PickupLastName { get; set; } = string.Empty;

    [JsonPropertyName("company_name")]
    public string CompanyName { get; set; } = string.Empty;

    [JsonPropertyName("pickup_address")]
    public string PickupAddress { get; set; } = string.Empty;

    [JsonPropertyName("pickup_address_2")]
    public string? PickupAddress2 { get; set; }

    [JsonPropertyName("pickup_city")]
    public string PickupCity { get; set; } = string.Empty;

    [JsonPropertyName("pickup_state")]
    public string PickupState { get; set; } = string.Empty;

    [JsonPropertyName("pickup_country")]
    public string PickupCountry { get; set; } = string.Empty;

    [JsonPropertyName("pickup_pincode")]
    public int PickupPincode { get; set; }

    [JsonPropertyName("pickup_email")]
    public string PickupEmail { get; set; } = string.Empty;

    [JsonPropertyName("pickup_phone")]
    public string PickupPhone { get; set; } = string.Empty;

    [JsonPropertyName("pickup_isd_code")]
    public string PickupIsdCode { get; set; } = "91";

    [JsonPropertyName("shipping_customer_name")]
    public string ShippingCustomerName { get; set; } = string.Empty;

    [JsonPropertyName("shipping_last_name")]
    public string ShippingLastName { get; set; } = string.Empty;

    [JsonPropertyName("shipping_address")]
    public string ShippingAddress { get; set; } = string.Empty;

    [JsonPropertyName("shipping_address_2")]
    public string? ShippingAddress2 { get; set; }

    [JsonPropertyName("shipping_city")]
    public string ShippingCity { get; set; } = string.Empty;

    [JsonPropertyName("shipping_country")]
    public string ShippingCountry { get; set; } = string.Empty;

    [JsonPropertyName("shipping_pincode")]
    public int ShippingPincode { get; set; }

    [JsonPropertyName("shipping_state")]
    public string ShippingState { get; set; } = string.Empty;

    [JsonPropertyName("shipping_email")]
    public string ShippingEmail { get; set; } = string.Empty;

    [JsonPropertyName("shipping_isd_code")]
    public string ShippingIsdCode { get; set; } = "91";

    [JsonPropertyName("shipping_phone")]
    public long ShippingPhone { get; set; }

    [JsonPropertyName("order_items")]
    public List<CreateReturnOrderItemRequest> OrderItems { get; set; } = [];

    [JsonPropertyName("payment_method")]
    public string PaymentMethod { get; set; } = "PREPAID";

    [JsonPropertyName("total_discount")]
    public string TotalDiscount { get; set; } = "0";

    [JsonPropertyName("sub_total")]
    public decimal SubTotal { get; set; }

    [JsonPropertyName("length")]
    public decimal Length { get; set; }

    [JsonPropertyName("breadth")]
    public decimal Breadth { get; set; }

    [JsonPropertyName("height")]
    public decimal Height { get; set; }

    [JsonPropertyName("weight")]
    public decimal Weight { get; set; }
}

public sealed class CreateReturnOrderItemRequest
{
    [JsonPropertyName("sku")]
    public string Sku { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("units")]
    public int Units { get; set; }

    [JsonPropertyName("selling_price")]
    public decimal SellingPrice { get; set; }

    [JsonPropertyName("discount")]
    public decimal Discount { get; set; }

    [JsonPropertyName("qc_enable")]
    public bool QcEnable { get; set; } = true;

    [JsonPropertyName("hsn")]
    public string? Hsn { get; set; }

    [JsonPropertyName("brand")]
    public string Brand { get; set; } = string.Empty;

    [JsonPropertyName("qc_size")]
    public string? QcSize { get; set; }
}
