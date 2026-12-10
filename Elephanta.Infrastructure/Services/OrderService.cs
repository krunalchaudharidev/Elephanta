using Elephanta.Application.Features.Cart.Interfaces;
using Elephanta.Application.Features.Offers.Interfaces;
using Elephanta.Application.Features.Orders.DTOs;
using Elephanta.Application.Features.Orders.Interfaces;
using Elephanta.Application.Features.Payments.Interfaces;
using Elephanta.Application.Features.Shipments.Interfaces;
using Elephanta.Application.Features.Shiprocket.DTOs;
using Elephanta.Application.Features.Shiprocket.Interfaces;
using Elephanta.Application.Features.WebsiteSettings.Interfaces;
using Elephanta.Domain.Entities;
using Elephanta.Domain.Enums;
using Microsoft.Extensions.Configuration;
using System.Globalization;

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
    private readonly IRazorPaymentService _razorPaymentService;
    private readonly IWebsiteSettingRepository _websiteSettingRepository;

    public OrderService(
        ICartService cartService,
        IOrderRepository orderRepository,
        IOfferService offerService,
        IShiprocketService shiprocketService,
        IConfiguration configuration,
        IOrderShipmentRepository orderShipmentRepository,
        IPaymentRepository paymentRepository,
        IRazorPaymentService razorPaymentService,
        IWebsiteSettingRepository websiteSettingRepository)
    {
        _cartService = cartService;
        _orderRepository = orderRepository;
        _offerService = offerService;
        _shiprocketService = shiprocketService;
        _configuration = configuration;
        _orderShipmentRepository = orderShipmentRepository;
        _paymentRepository = paymentRepository;
        _razorPaymentService = razorPaymentService;
        _websiteSettingRepository = websiteSettingRepository;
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
        var guestPhoneNumber = userId.HasValue ? null : request.GuestPhone;
        if (!userId.HasValue && string.IsNullOrWhiteSpace(guestPhoneNumber))
        {
            guestPhoneNumber = request.ShippingAddress.PhoneNumber;
        }

        bool? couponValid = null;
        string? couponError = null;
        var couponDiscount = 0m;
        Offer? appliedOffer = null;
        if (!string.IsNullOrWhiteSpace(cart.CouponCode))
        {
            appliedOffer = await _offerService.GetOfferByCodeAsync(cart.CouponCode);
            var validation = await _offerService.TryCalculateCouponDiscountAsync(
                appliedOffer,
                subtotal,
                DateTime.UtcNow,
                userId,
                userId.HasValue ? null : request.GuestEmail,
                guestPhoneNumber);
            couponValid = validation.IsValid;
            couponDiscount = validation.Discount;
            couponError = validation.Error;
        }

        var courierDetails = await GetCourierDetailsAsync(
            cartItems,
            subtotal,
            couponDiscount,
            request.ShippingAddress.PostalCode,
            request.PaymentMethod,
            cancellationToken);

        var websiteSetting = await _websiteSettingRepository.GetAsync();
        var freeShippingThreshold = websiteSetting?.FreeShippingOnOrdersAbove ?? 0m;
        var shippingCharge = CalculateShippingCharge(
            subtotal,
            courierDetails.CourierCompany.Rate,
            freeShippingThreshold);
        var isCod = string.Equals(request.PaymentMethod, "COD", StringComparison.OrdinalIgnoreCase);
        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = $"ORD-{Guid.NewGuid():N}"[..20].ToUpperInvariant(),
            UserId = userId,
            GuestEmail = userId.HasValue ? null : request.GuestEmail,
            GuestPhoneNumber = guestPhoneNumber,
            Status = isCod ? OrderStatus.Confirmed : OrderStatus.Pending,
            Subtotal = subtotal,
            DiscountAmount = couponDiscount,
            TaxAmount = 0m,
            ShippingAmount = shippingCharge,
            ShippingCost = courierDetails.CourierCompany.Rate,
            TotalAmount = Math.Max(0m, subtotal - couponDiscount) + shippingCharge,
            Currency = "INR",
            CreatedAt = DateTime.UtcNow,
            Items = orderItems,
            Addresses = CreateAddresses(request),
            StatusHistory = isCod
                ?
                [
                    new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        PreviousStatus = null,
                        NewStatus = OrderStatus.Pending.ToString(),
                        Note = "Order placed successfully and awaiting confirmation.",
                        ChangedByUserId = userId,
                        CreatedAt = DateTime.UtcNow
                    },
                    new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        PreviousStatus = OrderStatus.Pending.ToString(),
                        NewStatus = OrderStatus.Confirmed.ToString(),
                        Note = "Order has been confirmed by the admin.",
                        ChangedByUserId = userId,
                        CreatedAt = DateTime.UtcNow
                    }
                ]
                :
                [
                    new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        PreviousStatus = null,
                        NewStatus = OrderStatus.Pending.ToString(),
                        Note = "Order placed successfully and awaiting confirmation.",
                        ChangedByUserId = userId,
                        CreatedAt = DateTime.UtcNow
                    }
                ]
        };

        var savedOrder = await _orderRepository.AddAsync(order);
        if (couponValid == true && appliedOffer is not null)
        {
            await _offerService.AddOfferUsageAsync(new OfferUsage
            {
                Id = Guid.NewGuid(),
                OfferId = appliedOffer.Id,
                UserId = userId,
                GuestEmail = userId.HasValue ? null : request.GuestEmail,
                GuestPhoneNumber = guestPhoneNumber,
                OrderId = savedOrder.Id,
                DiscountAmount = couponDiscount,
                UsedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            });
        }

        var razorPaymentOrder = !isCod
            ? await _razorPaymentService.CreateOrderAsync(
                savedOrder.TotalAmount,
                savedOrder.Currency ?? "INR",
                $"ELP-{savedOrder.OrderNumber}",
                cancellationToken: cancellationToken)
            : null;

        await _paymentRepository.AddAsync(new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = savedOrder.Id,
            Provider = isCod ? "Manual" : "Razorpay",
            PaymentMethod = isCod ? PaymentMethod.COD : PaymentMethod.Prepaid,
            ProviderOrderId = razorPaymentOrder?.Id,
            Amount = savedOrder.TotalAmount,
            Currency = savedOrder.Currency,
            Status = PaymentStatus.Pending,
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
            ShipmentStatus = ShiprocketShipmentStatus.PickupQueued,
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
            OrderNumber = savedOrder.OrderNumber,
            RazorPaymentOrderId = razorPaymentOrder?.Id
        };
    }

    public async Task<bool> CancelOrderLocallyAsync(Guid orderId, Guid? changedByUserId)
    {
        var order = await _orderRepository.GetByIdWithDetailsAsync(orderId);
        if (order is null)
        {
            return false;
        }

        var orderShipment = await _orderShipmentRepository.GetByOrderIdAsync(orderId);
        if (orderShipment is null)
        {
            return false;
        }

        var previousStatus = order.Status;
        order.Status = OrderStatus.Cancelled;
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            PreviousStatus = previousStatus.ToString(),
            NewStatus = order.Status.ToString(),
            Note = "Order cancelled.",
            ChangedByUserId = changedByUserId,
            CreatedAt = DateTime.UtcNow
        });
        await _orderRepository.UpdateAsync(order);

        orderShipment.ShipmentStatus = ShiprocketShipmentStatus.Cancelled;
        orderShipment.Note = "Order cancelled.";
        orderShipment.UpdatedAt = DateTime.UtcNow;
        await _orderShipmentRepository.UpdateAsync(orderShipment);

        return true;
    }

    public async Task<decimal> GetShippingChargesAsync(
        IReadOnlyCollection<CartItem> cartItems,
        decimal subtotal,
        decimal discountAmount,
        string deliveryPostalCode,
        string paymentMethod,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cartItems);
        ArgumentException.ThrowIfNullOrWhiteSpace(deliveryPostalCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(paymentMethod);

        if (cartItems.Count == 0)
        {
            return 0m;
        }

        var courierDetails = await GetCourierDetailsAsync(
            cartItems,
            subtotal,
            discountAmount,
            deliveryPostalCode,
            paymentMethod,
            cancellationToken);
        var websiteSetting = await _websiteSettingRepository.GetAsync();
        var freeShippingThreshold = websiteSetting?.FreeShippingOnOrdersAbove ?? 0m;

        return CalculateShippingCharge(subtotal, courierDetails.CourierCompany.Rate, freeShippingThreshold);
    }

    private async Task<CourierDetails> GetCourierDetailsAsync(
        IReadOnlyCollection<CartItem> cartItems,
        decimal subtotal,
        decimal discountAmount,
        string deliveryPostalCode,
        string paymentMethod,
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

        if (!int.TryParse(deliveryPostalCode, NumberStyles.Integer, CultureInfo.InvariantCulture, out var deliveryPostcode) || deliveryPostcode <= 0)
        {
            throw new ArgumentException("A valid shipping postal code is required for courier serviceability.", nameof(deliveryPostalCode));
        }

        var totalProductWeight = cartItems.Sum(item => GetPositiveOrDefault(item.Product!.GrossWeight, 0.15m) * item.Quantity);
        var packageLength = cartItems.Max(item => GetPositiveOrDefault(item.Product!.PackageLength, 12m));
        var packageBreadth = cartItems.Max(item => GetPositiveOrDefault(item.Product!.PackageBreadth, 10m));
        var packageHeight = cartItems.Sum(item => GetPositiveOrDefault(item.Product!.PackageHeight, 4m) * item.Quantity);

        // Packaging allowance (cm)
        const decimal packagingAllowance = 2m;
        packageLength += packagingAllowance;
        packageBreadth += packagingAllowance;
        packageHeight += packagingAllowance;

        // Packaging weight (kg)
        const decimal packagingWeight = 0.05m;
        var packageWeight = totalProductWeight + packagingWeight;

        var serviceabilityRequest = new CourierServiceabilityRequest
        {
            PickupPostcode = pickupPostcode,
            DeliveryPostcode = deliveryPostcode,
            Cod = string.Equals(paymentMethod, "COD", StringComparison.OrdinalIgnoreCase),
            Weight = packageWeight.ToString(CultureInfo.InvariantCulture),
            Length = Convert.ToInt32(Math.Ceiling(packageLength)),
            Breadth = Convert.ToInt32(Math.Ceiling(packageBreadth)),
            Height = Convert.ToInt32(Math.Ceiling(packageHeight)),
            DeclaredValue = Convert.ToInt32(Math.Ceiling(Math.Max(0m, subtotal - discountAmount))),
            Mode = "SURFACE"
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

        return new CourierDetails(
            preferredCourier,
            packageWeight,
            packageLength,
            packageBreadth,
            packageHeight);
    }

    private static decimal CalculateShippingCharge(decimal subtotal, decimal courierRate, decimal freeShippingThreshold)
    {
        // Orders meeting the configured threshold receive free shipping.
        if (freeShippingThreshold > 0m && subtotal >= freeShippingThreshold)
        {
            return 0m;
        }

        // Keep courier charges of 50 or less unchanged.
        if (courierRate <= 50m)
        {
            return courierRate;
        }

        // Cap courier charges above 50 and up to 100 at 50.
        if (courierRate <= 100m)
        {
            return 50m;
        }

        // Reduce courier charges above 100 by half.
        return courierRate / 2m;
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
