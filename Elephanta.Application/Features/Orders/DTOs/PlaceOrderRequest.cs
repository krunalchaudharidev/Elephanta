namespace Elephanta.Application.Features.Orders.DTOs;

public sealed class PlaceOrderRequest
{
    public string? GuestEmail { get; set; }

    public Guid? GuestCartId { get; set; }

    public CheckoutAddressDto ShippingAddress { get; set; } = null!;

    public bool IsBillingSameAsShipping { get; set; } = true;

    public CheckoutAddressDto? BillingAddress { get; set; }

    public string PaymentMethod { get; set; } = null!;

    public string? CouponCode { get; set; }

    public int? SelectedCourierCompanyId { get; set; }
}

public sealed class CheckoutAddressDto
{
    public string RecipientName { get; set; } = null!;

    public string PhoneNumber { get; set; } = null!;

    public string AddressLine1 { get; set; } = null!;

    public string? AddressLine2 { get; set; }

    public string City { get; set; } = null!;

    public string State { get; set; } = null!;

    public string PostalCode { get; set; } = null!;

    public string Country { get; set; } = "India";
}
