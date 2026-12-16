using Elephanta.Application.Features.Cart.Interfaces;
using Elephanta.Application.Common;
using Elephanta.Application.Features.Catalog.Interfaces;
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
using Elephanta.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Globalization;

namespace Elephanta.Infrastructure.Services;

public class OrderService : IOrderService
{
    private readonly ICartService _cartService;
    private readonly IProductRepository _productRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IOfferService _offerService;
    private readonly IShiprocketService _shiprocketService;
    private readonly IConfiguration _configuration;
    private readonly IOrderShipmentRepository _orderShipmentRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IRazorPaymentService _razorPaymentService;
    private readonly IWebsiteSettingRepository _websiteSettingRepository;
    private readonly ElephantaDbContext _db;

    public OrderService(
        ICartService cartService,
        IProductRepository productRepository,
        IOrderRepository orderRepository,
        IOfferService offerService,
        IShiprocketService shiprocketService,
        IConfiguration configuration,
        IOrderShipmentRepository orderShipmentRepository,
        IPaymentRepository paymentRepository,
        IRazorPaymentService razorPaymentService,
        IWebsiteSettingRepository websiteSettingRepository,
        ElephantaDbContext db)
    {
        _cartService = cartService;
        _productRepository = productRepository;
        _orderRepository = orderRepository;
        _offerService = offerService;
        _shiprocketService = shiprocketService;
        _configuration = configuration;
        _orderShipmentRepository = orderShipmentRepository;
        _paymentRepository = paymentRepository;
        _razorPaymentService = razorPaymentService;
        _websiteSettingRepository = websiteSettingRepository;
        _db = db;
    }

    public async Task<OrderDetailsResponse?> GetMyOrderAsync(Guid userId, Guid orderId)
    {
        var order = await _orderRepository.GetByIdWithDetailsAsync(orderId);
        if (order is null || order.UserId != userId)
        {
            return null;
        }

        var response = ToOrderDetailsResponse(order);
        response.OfferUsages = MapOfferUsages(
            await _orderRepository.GetOfferUsagesByOrderIdAsync(order.Id));
        return response;
    }

    public async Task<(bool IsValidFilter, List<MyOrderSummaryResponse> Orders)> GetMyOrdersAsync(
        Guid userId,
        string filter,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetStatusesForFilter(filter, out var statuses))
        {
            return (false, []);
        }

        var customerStatuses = (statuses ?? Enum.GetValues<OrderStatus>())
            .Where(status => status != OrderStatus.Pending)
            .ToArray();
        var orders = await _orderRepository.GetByUserIdAsync(userId, customerStatuses, cancellationToken);
        var responses = orders.Select(order => new MyOrderSummaryResponse
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            Status = order.Status.ToString(),
            Subtotal = order.Subtotal,
            DiscountAmount = order.DiscountAmount,
            TaxAmount = order.TaxAmount,
            ShippingAmount = order.ShippingAmount,
            TotalAmount = order.TotalAmount,
            Currency = order.Currency,
            CreatedAt = order.CreatedAt
        }).ToList();
        return (true, responses);
    }

    public async Task<(bool IsValidRequest, PagedResult<AdminOrderSummaryResponse> Orders)> GetOrdersForAdminAsync(
        int pageNumber,
        int pageSize,
        string filter,
        CancellationToken cancellationToken = default)
    {
        var skip = ((long)pageNumber - 1) * pageSize;
        if (pageNumber < 1 || pageSize < 1 || pageSize > 100 || skip > int.MaxValue ||
            !TryGetStatusesForFilter(filter, out var statuses))
        {
            return (false, new PagedResult<AdminOrderSummaryResponse>
            {
                PageNumber = pageNumber,
                PageSize = pageSize
            });
        }

        var page = await _orderRepository.GetOrdersAsync(
            pageNumber,
            pageSize,
            statuses,
            cancellationToken);

        return (true, new PagedResult<AdminOrderSummaryResponse>
        {
            Items = page.Items.Select(ToAdminOrderSummaryResponse).ToList(),
            TotalCount = page.TotalCount,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize
        });
    }

    public async Task<AdminOrderDetailsResponse?> GetOrderDetailsForAdminAsync(Guid orderId)
    {
        var order = await _orderRepository.GetByIdWithDetailsAsync(orderId);
        if (order is null)
        {
            return null;
        }

        var response = ToAdminOrderDetailsResponse(order);
        var offerUsages = await _orderRepository.GetOfferUsagesByOrderIdAsync(orderId);
        response.OfferUsages = offerUsages.Select(usage => new OrderOfferUsageDetailsResponse
        {
            Id = usage.Id,
            OfferId = usage.OfferId,
            OfferName = usage.Offer?.Name,
            OfferCode = usage.Offer?.Code,
            UserId = usage.UserId,
            GuestEmail = usage.GuestEmail,
            GuestPhoneNumber = usage.GuestPhoneNumber,
            DiscountAmount = usage.DiscountAmount,
            UsedAt = usage.UsedAt
        }).ToList();
        return response;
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

        var guestPhoneNumber = userId.HasValue ? null : request.GuestPhone;
        if (!userId.HasValue && string.IsNullOrWhiteSpace(guestPhoneNumber))
        {
            guestPhoneNumber = request.ShippingAddress.PhoneNumber;
        }
        foreach (var cartItem in cartItems)
        {
            if (cartItem.Product is null || cartItem.Product.IsDeleted || !cartItem.Product.IsActive)
            {
                throw new InvalidOperationException("One or more cart products are unavailable.");
            }

            if (cartItem.Quantity <= 0)
            {
                throw new InvalidOperationException("Cart item quantities must be positive.");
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
        var totalAmount = Math.Max(0m, subtotal - couponDiscount) + shippingCharge;
        var addresses = CreateAddresses(request);
        var pendingOrders = await _orderRepository.GetPendingOrdersAsync(
            userId,
            userId.HasValue ? null : request.GuestEmail,
            guestPhoneNumber,
            cancellationToken);

        if (!isCod)
        {
            var appliedOfferId = couponValid == true ? appliedOffer?.Id : null;
            Order? reusablePendingOrder = null;
            Payment? reusablePayment = null;
            foreach (var pendingOrder in pendingOrders)
            {
                if (!CanReusePendingOrder(
                        pendingOrder,
                        cart.Id,
                        orderItems,
                        addresses,
                        appliedOfferId,
                        couponDiscount,
                        subtotal,
                        shippingCharge,
                        totalAmount))
                {
                    continue;
                }

                reusablePayment = pendingOrder.Payments.FirstOrDefault(payment =>
                    payment.PaymentMethod == PaymentMethod.Prepaid &&
                    payment.Status == PaymentStatus.Pending &&
                    string.Equals(payment.Provider, "Razorpay", StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(payment.ProviderOrderId) &&
                    payment.Amount == totalAmount);
                if (reusablePayment is not null)
                {
                    reusablePendingOrder = pendingOrder;
                    break;
                }
            }

            if (reusablePendingOrder is not null && reusablePayment is not null)
            {
                return new PlaceOrderResponse
                {
                    OrderId = reusablePendingOrder.Id,
                    OrderNumber = reusablePendingOrder.OrderNumber,
                    RazorPaymentOrderId = reusablePayment.ProviderOrderId,
                    RazorpayKeyId = _configuration["Razorpay:KeyId"],
                    AmountInPaise = decimal.ToInt64(reusablePayment.Amount * 100m),
                    Currency = reusablePayment.Currency ?? reusablePendingOrder.Currency ?? "INR"
                };
            }

        }

        await CancelPendingOrdersAsync(
            pendingOrders,
            userId,
            "Cancelled automatically because customer initiated a new checkout.",
            "Customer abandoned checkout and placed a new order.",
            cancellationToken);

        foreach (var cartItem in cartItems)
        {
            var availableStock = cartItem.Product!.StockQuantity - cartItem.Product.ReservedQuantity;
            if (cartItem.Quantity > availableStock)
            {
                throw new InvalidOperationException($"Insufficient stock for product '{cartItem.Product.Name}'.");
            }
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = $"ORD-{Guid.NewGuid():N}"[..20].ToUpperInvariant(),
            UserId = userId,
            GuestEmail = userId.HasValue ? null : request.GuestEmail,
            GuestPhoneNumber = guestPhoneNumber,
            CartId = isCod ? null : cart.Id,
            OfferId = isCod ? null : (couponValid == true ? appliedOffer?.Id : null),
            Status = isCod ? OrderStatus.Confirmed : OrderStatus.Pending,
            Subtotal = subtotal,
            DiscountAmount = couponDiscount,
            TaxAmount = 0m,
            ShippingAmount = shippingCharge,
            ShippingCost = courierDetails.CourierCompany.Rate,
            TotalAmount = totalAmount,
            Currency = "INR",
            CreatedAt = DateTime.UtcNow,
            Items = orderItems,
            Addresses = addresses,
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

        if (isCod)
        {
            // Add offer usage record if a valid coupon was applied if the order is COD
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

            // Update inventory for each product in the order
            foreach (var item in savedOrder.Items)
            {
                if (!item.ProductId.HasValue)
                {
                    continue;
                }

                var inventoryUpdated = await _productRepository.ApplyProductSaleAsync(
                    item.ProductId.Value,
                    item.Quantity,
                    isCod: true,
                    cancellationToken);
            }

            // Remove the cart item after successfully decreasing stock quantity
            foreach (var cartItem in cartItems)
            {
                await _cartService.DeleteItemAsync(cartItem.Id, cart.Id);
            }

            // Delete the cart after successfully processing the order
            await _cartService.DeleteCartAsync(cart.Id);
        }
        else
        {
            foreach (var item in savedOrder.Items)
            {
                if (!item.ProductId.HasValue)
                {
                    continue;
                }

                var reserved = await _productRepository.ReserveProductQuantityAsync(
                    item.ProductId.Value,
                    item.Quantity,
                    cancellationToken);
            }
        }

        return new PlaceOrderResponse
        {
            OrderId = savedOrder.Id,
            OrderNumber = savedOrder.OrderNumber,
            RazorPaymentOrderId = razorPaymentOrder?.Id,
            RazorpayKeyId = isCod ? null : _configuration["Razorpay:KeyId"],
            AmountInPaise = razorPaymentOrder?.Amount,
            Currency = razorPaymentOrder?.Currency ?? "INR"
        };
    }

    public async Task<bool> ConfirmPrepaidPaymentAsync(
        string razorpayOrderId,
        string razorpayPaymentId,
        string? razorpaySignature = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(razorpayOrderId);
        ArgumentException.ThrowIfNullOrWhiteSpace(razorpayPaymentId);

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var claimed = await _paymentRepository.TryMarkPaidAsync(
            razorpayOrderId,
            razorpayPaymentId,
            razorpaySignature,
            cancellationToken);

        if (!claimed)
        {
            var status = await _paymentRepository.GetStatusByProviderOrderIdAsync(razorpayOrderId, cancellationToken);
            await transaction.RollbackAsync(cancellationToken);
            return status == PaymentStatus.Paid;
        }

        var payment = await _paymentRepository.GetByProviderOrderIdAsync(razorpayOrderId);
        if (payment is null || payment.PaymentMethod != PaymentMethod.Prepaid)
        {
            throw new InvalidOperationException("Prepaid payment record was not found for the Razorpay order.");
        }

        payment.Status = PaymentStatus.Paid;
        payment.ProviderReference = razorpayPaymentId;
        payment.ProviderSignature = razorpaySignature ?? payment.ProviderSignature;
        payment.PaidAt ??= DateTime.UtcNow;
        payment.FailureReason = null;

        var order = await _orderRepository.GetByIdWithDetailsAsync(payment.OrderId);
        if (order is null)
        {
            throw new InvalidOperationException("Order was not found for the prepaid payment.");
        }

        if (order.Status != OrderStatus.Pending)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        var cartId = order.CartId;

        if (order.OfferId.HasValue)
        {
            await _offerService.AddOfferUsageAsync(new OfferUsage
            {
                Id = Guid.NewGuid(),
                OfferId = order.OfferId.Value,
                UserId = order.UserId,
                GuestEmail = order.UserId.HasValue ? null : order.GuestEmail,
                GuestPhoneNumber = order.UserId.HasValue ? null : order.GuestPhoneNumber,
                OrderId = order.Id,
                DiscountAmount = order.DiscountAmount,
                UsedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            });
        }
        
        // Update inventory for each product in the order
        foreach (var item in order.Items)
        {
            if (!item.ProductId.HasValue)
            {
                continue;
            }

            var inventoryUpdated = await _productRepository.ApplyProductSaleAsync(
                item.ProductId.Value,
                item.Quantity,
                isCod: false,
                cancellationToken);
        }

        var now = DateTime.UtcNow;
        var wasConfirmed = await _orderRepository.TryConfirmPendingOrderAsync(
            order.Id,
            new OrderStatusHistory
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                PreviousStatus = OrderStatus.Pending.ToString(),
                NewStatus = OrderStatus.Confirmed.ToString(),
                Note = "Order confirmed after successful Razorpay payment.",
                CreatedAt = now
            },
            now,
            cancellationToken);

        if (!wasConfirmed)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        if (cartId.HasValue)
        {
            var existingCartId = cartId.Value;
            var cartItems = await _cartService.GetItemsAsync(existingCartId);
            foreach (var cartItem in cartItems)
            {
                await _cartService.DeleteItemAsync(cartItem.Id, existingCartId);
            }

            await _cartService.DeleteCartAsync(existingCartId);
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static bool TryGetStatusesForFilter(string filter, out OrderStatus[]? statuses)
    {
        switch (filter?.Trim().ToUpperInvariant())
        {
            case "ALL":
                statuses = null;
                return true;
            case "PROCESSING":
                statuses =
                [
                    OrderStatus.Pending,
                    OrderStatus.Confirmed,
                    OrderStatus.Processing,
                    OrderStatus.ReadyToShip
                ];
                return true;
            case "SHIPPED":
                statuses = [OrderStatus.Shipped, OrderStatus.OutForDelivery];
                return true;
            case "DELIVERED":
                statuses = [OrderStatus.Delivered];
                return true;
            case "CANCELLED":
                statuses = [OrderStatus.Cancelled];
                return true;
            default:
                statuses = null;
                return false;
        }
    }

    private static OrderDetailsResponse ToOrderDetailsResponse(Order order)
    {
        return new OrderDetailsResponse
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            Status = order.Status.ToString(),
            Subtotal = order.Subtotal,
            DiscountAmount = order.DiscountAmount,
            TaxAmount = order.TaxAmount,
            ShippingAmount = order.ShippingAmount,
            TotalAmount = order.TotalAmount,
            Currency = order.Currency,
            CreatedAt = order.CreatedAt,
            Items = order.Items.Select(item => new OrderItemDetailsResponse
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                ProductSku = item.ProductSku,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                DiscountAmount = item.DiscountAmount,
                LineTotal = item.LineTotal
            }).ToList(),
            Addresses = order.Addresses.Select(address => new OrderAddressDetailsResponse
            {
                AddressType = address.AddressType,
                RecipientName = address.RecipientName,
                PhoneNumber = address.PhoneNumber,
                AddressLine1 = address.AddressLine1,
                AddressLine2 = address.AddressLine2,
                City = address.City,
                State = address.State,
                PostalCode = address.PostalCode,
                Country = address.Country
            }).ToList(),
            Payments = order.Payments.Select(payment => new OrderPaymentDetailsResponse
            {
                PaymentMethod = payment.PaymentMethod.ToString(),
                Status = payment.Status.ToString(),
                Amount = payment.Amount,
                Currency = payment.Currency,
                PaidAt = payment.PaidAt
            }).ToList(),
            StatusHistory = order.StatusHistory
                .OrderBy(history => history.CreatedAt)
                .Select(history => new OrderStatusHistoryDetailsResponse
                {
                    PreviousStatus = history.PreviousStatus,
                    NewStatus = history.NewStatus,
                    Note = history.Note,
                    CreatedAt = history.CreatedAt
                }).ToList()
        };
    }

    private static List<OrderOfferUsageDetailsResponse> MapOfferUsages(IEnumerable<OfferUsage> usages)
    {
        return usages.Select(usage => new OrderOfferUsageDetailsResponse
        {
            Id = usage.Id,
            OfferId = usage.OfferId,
            OfferName = usage.Offer?.Name,
            OfferCode = usage.Offer?.Code,
            UserId = usage.UserId,
            GuestEmail = usage.GuestEmail,
            GuestPhoneNumber = usage.GuestPhoneNumber,
            DiscountAmount = usage.DiscountAmount,
            UsedAt = usage.UsedAt
        }).ToList();
    }

    private static AdminOrderSummaryResponse ToAdminOrderSummaryResponse(Order order)
    {
        var response = new AdminOrderSummaryResponse();
        SetAdminOrderSummary(response, order);
        return response;
    }

    private static AdminOrderDetailsResponse ToAdminOrderDetailsResponse(Order order)
    {
        var response = new AdminOrderDetailsResponse();
        SetAdminOrderSummary(response, order);
        response.Items = order.Items.Select(ToOrderItemDetailsResponse).ToList();
        response.Addresses = order.Addresses.Select(ToOrderAddressDetailsResponse).ToList();
        response.StatusHistory = order.StatusHistory
            .OrderBy(history => history.CreatedAt)
            .Select(ToOrderStatusHistoryDetailsResponse)
            .ToList();
        response.Shipments = order.OrderShipments.Select(shipment => new OrderShipmentDetailsResponse
        {
            ShiprocketOrderId = shipment.ShiprocketOrderId,
            ShipmentId = shipment.ShipmentId,
            AwbCode = shipment.AwbCode,
            CourierCompanyId = shipment.CourierCompanyId,
            CourierName = shipment.CourierName,
            PickupLocation = shipment.PickupLocation,
            WeightKg = shipment.WeightKg,
            LengthCm = shipment.LengthCm,
            BreadthCm = shipment.BreadthCm,
            HeightCm = shipment.HeightCm,
            ShipmentStatus = shipment.ShipmentStatus.ToString(),
            IsPickupScheduled = shipment.IsPickupScheduled,
            PickupScheduledDate = shipment.PickupScheduledDate,
            EstimatedDeliveryDate = shipment.EstimatedDeliveryDate,
            DeliveredAt = shipment.DeliveredAt,
            LabelUrl = shipment.LabelUrl,
            InvoiceUrl = shipment.InvoiceUrl,
            ManifestUrl = shipment.ManifestUrl,
            TrackingUrl = shipment.TrackingUrl,
            Note = shipment.Note
        }).ToList();
        response.Payments = order.Payments.Select(ToOrderPaymentDetailsResponse).ToList();
        return response;
    }

    private static void SetAdminOrderSummary(AdminOrderSummaryResponse response, Order order)
    {
        response.Id = order.Id;
        response.UserId = order.UserId;
        response.UserName = order.User is null
            ? null
            : string.Join(" ", new[] { order.User.FirstName, order.User.MiddleName, order.User.LastName }
                .Where(name => !string.IsNullOrWhiteSpace(name)));
        response.UserEmail = order.User?.Email;
        response.UserPhone = order.User?.PhoneNumber;
        response.GuestEmail = order.GuestEmail;
        response.GuestPhoneNumber = order.GuestPhoneNumber;
        response.GuestName = order.Addresses.FirstOrDefault(address => string.Equals(address.AddressType, "Shipping", StringComparison.OrdinalIgnoreCase))?.RecipientName;
        response.OrderNumber = order.OrderNumber;
        response.Status = order.Status.ToString();
        response.Subtotal = order.Subtotal;
        response.DiscountAmount = order.DiscountAmount;
        response.TaxAmount = order.TaxAmount;
        response.ShippingAmount = order.ShippingAmount;
        response.ShippingCost = order.ShippingCost;
        response.TotalAmount = order.TotalAmount;
        response.Currency = order.Currency;
        response.CreatedAt = order.CreatedAt;
    }

    private static OrderItemDetailsResponse ToOrderItemDetailsResponse(OrderItem item)
    {
        return new OrderItemDetailsResponse
        {
            ProductId = item.ProductId,
            ProductName = item.ProductName,
            ProductSku = item.ProductSku,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            DiscountAmount = item.DiscountAmount,
            LineTotal = item.LineTotal
        };
    }

    private static OrderAddressDetailsResponse ToOrderAddressDetailsResponse(OrderAddress address)
    {
        return new OrderAddressDetailsResponse
        {
            AddressType = address.AddressType,
            RecipientName = address.RecipientName,
            PhoneNumber = address.PhoneNumber,
            AddressLine1 = address.AddressLine1,
            AddressLine2 = address.AddressLine2,
            City = address.City,
            State = address.State,
            PostalCode = address.PostalCode,
            Country = address.Country
        };
    }

    private static OrderPaymentDetailsResponse ToOrderPaymentDetailsResponse(Payment payment)
    {
        return new OrderPaymentDetailsResponse
        {
            PaymentMethod = payment.PaymentMethod.ToString(),
            Status = payment.Status.ToString(),
            Amount = payment.Amount,
            Currency = payment.Currency,
            PaidAt = payment.PaidAt
        };
    }

    private static OrderStatusHistoryDetailsResponse ToOrderStatusHistoryDetailsResponse(OrderStatusHistory history)
    {
        return new OrderStatusHistoryDetailsResponse
        {
            PreviousStatus = history.PreviousStatus,
            NewStatus = history.NewStatus,
            Note = history.Note,
            CreatedAt = history.CreatedAt
        };
    }

    private static bool CanReusePendingOrder(
        Order pendingOrder,
        Guid cartId,
        IReadOnlyCollection<OrderItem> currentItems,
        IReadOnlyCollection<OrderAddress> currentAddresses,
        Guid? offerId,
        decimal discountAmount,
        decimal subtotal,
        decimal shippingAmount,
        decimal totalAmount)
    {
        return pendingOrder.Status == OrderStatus.Pending &&
            pendingOrder.CartId == cartId &&
            pendingOrder.OfferId == offerId &&
            pendingOrder.Subtotal == subtotal &&
            pendingOrder.DiscountAmount == discountAmount &&
            pendingOrder.ShippingAmount == shippingAmount &&
            pendingOrder.TotalAmount == totalAmount &&
            string.Equals(pendingOrder.Currency, "INR", StringComparison.OrdinalIgnoreCase) &&
            HaveSameItems(pendingOrder.Items, currentItems) &&
            HaveSameAddresses(pendingOrder.Addresses, currentAddresses);
    }

    private static bool HaveSameItems(
        IEnumerable<OrderItem> existingItems,
        IReadOnlyCollection<OrderItem> currentItems)
    {
        var existing = existingItems.OrderBy(item => item.ProductId).ToArray();
        var current = currentItems.OrderBy(item => item.ProductId).ToArray();
        if (existing.Length != current.Length)
        {
            return false;
        }

        for (var index = 0; index < existing.Length; index++)
        {
            if (existing[index].ProductId != current[index].ProductId ||
                existing[index].Quantity != current[index].Quantity ||
                existing[index].UnitPrice != current[index].UnitPrice)
            {
                return false;
            }
        }

        return true;
    }

    private static bool HaveSameAddresses(
        IEnumerable<OrderAddress> existingAddresses,
        IReadOnlyCollection<OrderAddress> currentAddresses)
    {
        var existing = existingAddresses.ToArray();
        if (existing.Length != currentAddresses.Count)
        {
            return false;
        }

        foreach (var current in currentAddresses)
        {
            var saved = existing.FirstOrDefault(address =>
                string.Equals(address.AddressType, current.AddressType, StringComparison.OrdinalIgnoreCase));
            if (saved is null ||
                !HaveSameAddress(saved, current))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HaveSameAddress(OrderAddress left, OrderAddress right)
    {
        return HaveSameText(left.RecipientName, right.RecipientName) &&
            HaveSameText(left.PhoneNumber, right.PhoneNumber) &&
            HaveSameText(left.AddressLine1, right.AddressLine1) &&
            HaveSameText(left.AddressLine2, right.AddressLine2) &&
            HaveSameText(left.City, right.City) &&
            HaveSameText(left.State, right.State) &&
            HaveSameText(left.PostalCode, right.PostalCode) &&
            HaveSameText(left.Country, right.Country);
    }

    private static bool HaveSameText(string? left, string? right)
    {
        return string.Equals(
            string.IsNullOrWhiteSpace(left) ? null : left.Trim(),
            string.IsNullOrWhiteSpace(right) ? null : right.Trim(),
            StringComparison.OrdinalIgnoreCase);
    }

    private async Task CancelPendingOrdersAsync(
        IReadOnlyCollection<Order> existingPendingOrders,
        Guid? userId,
        string note,
        string failureReason,
        CancellationToken cancellationToken)
    {
        foreach (var pendingOrder in existingPendingOrders)
        {
            var now = DateTime.UtcNow;
            var wasCancelled = await _orderRepository.TryCancelPendingOrderAsync(
                pendingOrder.Id,
                new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    OrderId = pendingOrder.Id,
                    PreviousStatus = OrderStatus.Pending.ToString(),
                    NewStatus = OrderStatus.Cancelled.ToString(),
                    Note = note,
                    ChangedByUserId = userId,
                    CreatedAt = now
                },
                now,
                cancellationToken);

            if (!wasCancelled)
            {
                continue;
            }

            foreach (var item in pendingOrder.Items)
            {
                if (item.ProductId.HasValue)
                {
                    await _productRepository.ReleaseReservedProductQuantityAsync(
                        item.ProductId.Value,
                        item.Quantity,
                        cancellationToken);
                }
            }

            var pendingShipment = await _orderShipmentRepository.GetByOrderIdAsync(pendingOrder.Id);
            if (pendingShipment is not null)
            {
                pendingShipment.ShipmentStatus = ShiprocketShipmentStatus.Cancelled;
                pendingShipment.Note = note;
                pendingShipment.UpdatedAt = now;
                await _orderShipmentRepository.UpdateAsync(pendingShipment);
            }

            var pendingPayment = await _paymentRepository.GetByOrderIdAsync(pendingOrder.Id);
            if (pendingPayment is not null && pendingPayment.Status == PaymentStatus.Pending)
            {
                pendingPayment.Status = PaymentStatus.Failed;
                pendingPayment.FailureReason = failureReason;
                pendingPayment.UpdatedAt = now;
                await _paymentRepository.UpdateAsync(pendingPayment);
            }
        }
    }

    public async Task<bool> CancelOrderLocallyAsync(Guid orderId, Guid? changedByUserId)
    {
        var order = await _orderRepository.GetByIdWithDetailsAsync(orderId);
        if (order is null)
        {
            return false;
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            return true;
        }

        var orderShipment = await _orderShipmentRepository.GetByOrderIdAsync(orderId);
        if (orderShipment is null)
        {
            return false;
        }

        await _offerService.ReleaseOfferUsageForOrderAsync(order.Id);

        var payment = await _paymentRepository.GetByOrderIdAsync(order.Id);
        var isCod = payment?.PaymentMethod == PaymentMethod.COD;
        var isPaidPrepaid = payment?.PaymentMethod == PaymentMethod.Prepaid && payment.Status == PaymentStatus.Paid;
        foreach (var item in order.Items)
        {
            if (!item.ProductId.HasValue)
            {
                continue;
            }

            if (isCod || isPaidPrepaid)
            {
                await _productRepository.RestoreProductSaleAsync(
                    item.ProductId.Value,
                    item.Quantity);
            }
            else if (payment?.PaymentMethod == PaymentMethod.Prepaid)
            {
                await _productRepository.ReleaseReservedProductQuantityAsync(
                    item.ProductId.Value,
                    item.Quantity);
            }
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

        if (payment is not null && payment.Status == PaymentStatus.Pending)
        {
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = "Order cancelled.";
            payment.UpdatedAt = DateTime.UtcNow;
            await _paymentRepository.UpdateAsync(payment);
        }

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

        // Round courier charges of 50 or less to the nearest whole rupee.
        if (courierRate <= 50m)
        {
            return decimal.Round(courierRate, 0, MidpointRounding.AwayFromZero);
        }

        // Cap courier charges above 50 and up to 100 at 50.
        if (courierRate <= 100m)
        {
            return 50m;
        }

        // Reduce courier charges above 100 by half.
        return decimal.Round(courierRate, 0, MidpointRounding.AwayFromZero) / 2m;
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
