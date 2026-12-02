using System.Globalization;
using Elephanta.Application.Features.Cart.Interfaces;
using Elephanta.Application.Features.Offers.Interfaces;
using Elephanta.Application.Features.Orders.DTOs;
using Elephanta.Application.Features.Orders.Interfaces;
using Elephanta.Application.Features.Payments.Interfaces;
using Elephanta.Application.Features.Shiprocket.DTOs;
using Elephanta.Application.Features.Shiprocket.Interfaces;
using Elephanta.Application.Features.Shipments.Interfaces;
using Elephanta.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace Elephanta.Infrastructure.Services;

public class OrderService : IOrderService
{
    private readonly ICartService _cartService;
    private readonly IOrderRepository _orderRepository;
    private readonly IOfferService _offerService;
    private readonly IShiprocketService _shiprocketService;
    private readonly IConfiguration _configuration;
    private readonly IOrderShipmentRepository _orderShipmentRepository;
    private readonly IPaymentRepository _paymentRepository;

    public OrderService(
        ICartService cartService,
        IOrderRepository orderRepository,
        IOfferService offerService,
        IShiprocketService shiprocketService,
        IConfiguration configuration,
        IOrderShipmentRepository orderShipmentRepository,
        IPaymentRepository paymentRepository)
    {
        _cartService = cartService;
        _orderRepository = orderRepository;
        _offerService = offerService;
        _shiprocketService = shiprocketService;
        _configuration = configuration;
        _orderShipmentRepository = orderShipmentRepository;
        _paymentRepository = paymentRepository;
    }

    public async Task<PlaceOrderResponse> PlaceOrderAsync(
        Guid? userId,
        string? sessionId,
        PlaceOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request);

        if (!userId.HasValue && string.IsNullOrWhiteSpace(sessionId))
        {
            throw new ArgumentException("Session ID is required for guest checkout.", nameof(sessionId));
        }

        var cart = await _cartService.GetCartAsync(userId, userId.HasValue ? null : sessionId);
        if (cart is null)
        {
            throw new InvalidOperationException("Cart not found.");
        }

        var cartItems = await _cartService.GetItemsAsync(cart.Id);
        if (cartItems.Count == 0)
        {
            throw new InvalidOperationException("Cannot place an order with an empty cart.");
        }

        foreach (var cartItem in cartItems)
        {
            if (cartItem.Product is null || cartItem.Product.IsDeleted || !cartItem.Product.IsActive)
            {
                throw new InvalidOperationException("One or more cart products are unavailable.");
            }

            if (cartItem.Quantity <= 0 || cartItem.Quantity > cartItem.Product.StockQuantity)
            {
                throw new InvalidOperationException($"Insufficient stock for product '{cartItem.Product.Name}'.");
            }
        }

        var orderItems = cartItems.Select(cartItem =>
        {
            var price = cartItem.Product.Price;
            return new OrderItem
            {
                Id = Guid.NewGuid(),
                ProductId = cartItem.ProductId,
                ProductName = cartItem.Product.Name,
                ProductSku = cartItem.Product.SKU,
                Quantity = cartItem.Quantity,
                UnitPrice = price,
                DiscountAmount = 0m,
                LineTotal = price * cartItem.Quantity,
                CreatedAt = DateTime.UtcNow
            };
        }).ToList();

        var subtotal = orderItems.Sum(item => item.LineTotal);
        var courierDetails = await GetCourierDetailsAsync(cartItems, subtotal, request, cancellationToken);

        bool? couponValid = null;
        string? couponError = null;
        var couponDiscount = 0m;
        if (!string.IsNullOrWhiteSpace(cart.CouponCode))
        {
            var offer = await _offerService.GetOfferByCodeAsync(cart.CouponCode);
            couponValid = _cartService.TryCalculateCouponDiscount(offer, subtotal, DateTime.UtcNow, out couponDiscount, out couponError);
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = $"ORD-{Guid.NewGuid():N}"[..20].ToUpperInvariant(),
            UserId = userId,
            GuestEmail = userId.HasValue ? null : request.GuestEmail,
            GuestPhoneNumber = userId.HasValue ? null : request.ShippingAddress.PhoneNumber,
            Status = "Pending",
            Subtotal = subtotal,
            DiscountAmount = couponDiscount,
            TaxAmount = 0m,
            ShippingAmount = courierDetails.CourierCompany.Rate,
            TotalAmount = Math.Max(0m, subtotal - couponDiscount) + courierDetails.CourierCompany.Rate,
            Currency = "INR",
            CreatedAt = DateTime.UtcNow,
            Items = orderItems,
            Addresses = CreateAddresses(request),
            StatusHistory =
            [
                new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    PreviousStatus = null,
                    NewStatus = "Pending",
                    Note = "Order placed successfully and awaiting confirmation.",
                    ChangedByUserId = userId,
                    CreatedAt = DateTime.UtcNow
                }
            ]
        };

        var savedOrder = await _orderRepository.AddAsync(order);
        var isCod = string.Equals(request.PaymentMethod, "COD", StringComparison.OrdinalIgnoreCase);
        await _paymentRepository.AddAsync(new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = savedOrder.Id,
            Provider = isCod ? "Manual" : "Prepaid",
            PaymentMethod = isCod ? "COD" : "Prepaid",
            Amount = savedOrder.TotalAmount,
            Currency = savedOrder.Currency,
            Status = "Pending",
            PaidAt = null,
            CreatedAt = DateTime.UtcNow
        });

        var now = DateTime.UtcNow;
        await _orderShipmentRepository.AddAsync(new OrderShipment
        {
            Id = Guid.NewGuid(),
            OrderId = savedOrder.Id,
            CourierCompanyId = courierDetails.CourierCompany.CourierCompanyId,
            CourierName = courierDetails.CourierCompany.CourierName,
            PickupLocation = _configuration["Shiprocket:PickupLocation"],
            WeightKg = courierDetails.WeightKg,
            LengthCm = courierDetails.LengthCm,
            BreadthCm = courierDetails.BreadthCm,
            HeightCm = courierDetails.HeightCm,
            ShipmentStatus = "Pending",
            Note = "Shipment is awaiting creation.",
            CreatedAt = now,
            UpdatedAt = now
        });

        // Remove cart and cart items if payment method is COD
        if (isCod)
        {
            // Remove cart items
            foreach (var item in cartItems)
            {
                await _cartService.DeleteItemAsync(item.Id, cart.Id);
            }

            // Remove cart
            await _cartService.DeleteCartAsync(cart.Id);
        }

        return new PlaceOrderResponse
        {
            OrderId = savedOrder.Id,
            OrderNumber = savedOrder.OrderNumber
        };
    }

    private async Task<CourierDetails> GetCourierDetailsAsync(
        IReadOnlyCollection<CartItem> cartItems,
        decimal subtotal,
        PlaceOrderRequest orderRequest,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(
                _configuration["Shiprocket:PickupPostcode"],
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var pickupPostcode) || pickupPostcode <= 0)
        {
            throw new InvalidOperationException("A valid Shiprocket pickup postcode is not configured.");
        }

        if (!int.TryParse(orderRequest.ShippingAddress.PostalCode, NumberStyles.Integer, CultureInfo.InvariantCulture, out var deliveryPostcode) || deliveryPostcode <= 0)
        {
            throw new ArgumentException("A valid shipping postal code is required for courier serviceability.", nameof(orderRequest));
        }

        var totalProductWeight = cartItems.Sum(item => GetPositiveOrDefault(item.Product!.GrossWeight, 0.15m) * item.Quantity);
        var packageLength = cartItems.Max(item => GetPositiveOrDefault(item.Product!.PackageLength, 12m));
        var packageBreadth = cartItems.Max(item => GetPositiveOrDefault(item.Product!.PackageBreadth, 10m));
        var packageHeight = cartItems.Sum(item => GetPositiveOrDefault(item.Product!.PackageHeight, 4m) * item.Quantity);

        const decimal packagingAllowance = 2m;
        packageLength += packagingAllowance;
        packageBreadth += packagingAllowance;
        packageHeight += packagingAllowance;

        const decimal packagingWeight = 0.05m;
        var packageWeight = totalProductWeight + packagingWeight;

        var serviceabilityRequest = new CourierServiceabilityRequest
        {
            PickupPostcode = pickupPostcode,
            DeliveryPostcode = deliveryPostcode,
            Cod = string.Equals(orderRequest.PaymentMethod, "COD", StringComparison.OrdinalIgnoreCase),
            Weight = packageWeight.ToString(CultureInfo.InvariantCulture),
            Length = Convert.ToInt32(Math.Ceiling(packageLength)),
            Breadth = Convert.ToInt32(Math.Ceiling(packageBreadth)),
            Height = Convert.ToInt32(Math.Ceiling(packageHeight)),
            DeclaredValue = Convert.ToInt32(Math.Ceiling(subtotal))
        };

        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var preferredCourier = await _shiprocketService.CheckCourierServiceabilityAsync(
            token,
            serviceabilityRequest,
            cancellationToken);
        if (preferredCourier is null)
        {
            throw new InvalidOperationException("No courier service is available for the shipping address.");
        }

        if (orderRequest.SelectedCourierCompanyId.HasValue &&
            orderRequest.SelectedCourierCompanyId.Value != preferredCourier.CourierCompanyId)
        {
            throw new InvalidOperationException("The selected courier company is not available for this shipment.");
        }

        return new CourierDetails(
            preferredCourier,
            packageWeight,
            packageLength,
            packageBreadth,
            packageHeight);
    }

    private sealed record CourierDetails(
        CourierCompany CourierCompany,
        decimal WeightKg,
        decimal LengthCm,
        decimal BreadthCm,
        decimal HeightCm);

    private static decimal GetPositiveOrDefault(decimal? value, decimal defaultValue)
    {
        return value is > 0m ? value.Value : defaultValue;
    }

    private static List<OrderAddress> CreateAddresses(PlaceOrderRequest request)
    {
        var addresses = new List<OrderAddress>
        {
            CreateAddress(request.ShippingAddress, "Shipping")
        };

        if (!request.IsBillingSameAsShipping)
        {
            addresses.Add(CreateAddress(request.BillingAddress!, "Billing"));
        }

        return addresses;
    }

    private static OrderAddress CreateAddress(CheckoutAddressDto address, string addressType)
    {
        return new OrderAddress
        {
            Id = Guid.NewGuid(),
            AddressType = addressType,
            RecipientName = address.RecipientName,
            PhoneNumber = address.PhoneNumber,
            AddressLine1 = address.AddressLine1,
            AddressLine2 = address.AddressLine2,
            City = address.City,
            State = address.State,
            PostalCode = address.PostalCode,
            Country = address.Country,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static void ValidateRequest(PlaceOrderRequest request)
    {
        if (request.ShippingAddress is null)
        {
            throw new ArgumentException("Shipping address is required.", nameof(request));
        }

        ValidateAddress(request.ShippingAddress, "Shipping");

        if (!request.IsBillingSameAsShipping)
        {
            if (request.BillingAddress is null)
            {
                throw new ArgumentException("Billing address is required when it differs from shipping address.", nameof(request));
            }

            ValidateAddress(request.BillingAddress, "Billing");
        }

        if (string.IsNullOrWhiteSpace(request.PaymentMethod))
        {
            throw new ArgumentException("Payment method is required.", nameof(request));
        }
    }

    private static void ValidateAddress(CheckoutAddressDto address, string addressType)
    {
        if (string.IsNullOrWhiteSpace(address.RecipientName) ||
            string.IsNullOrWhiteSpace(address.PhoneNumber) ||
            string.IsNullOrWhiteSpace(address.AddressLine1) ||
            string.IsNullOrWhiteSpace(address.City) ||
            string.IsNullOrWhiteSpace(address.State) ||
            string.IsNullOrWhiteSpace(address.PostalCode) ||
            string.IsNullOrWhiteSpace(address.Country))
        {
            throw new ArgumentException($"A complete {addressType.ToLowerInvariant()} address is required.");
        }
    }
}
