using Elephanta.Application.Common;
using Elephanta.Application.Features.Orders.DTOs;
using Elephanta.Application.Features.Orders.Interfaces;
using Elephanta.Application.Features.Shiprocket.DTOs;
using Elephanta.Application.Features.Shiprocket.Interfaces;
using Elephanta.Application.Features.Shipments.Interfaces;
using Elephanta.API.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Elephanta.Domain.Constants;
using Elephanta.Domain.Enums;
using System.Globalization;

namespace Elephanta.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrderController : ControllerBase
{
    private readonly IShiprocketService _shiprocketService;
    private readonly IOrderService _orderService;
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderShipmentRepository _orderShipmentRepository;
    private readonly IConfiguration _configuration;

    public OrderController(
        IShiprocketService shiprocketService,
        IOrderService orderService,
        IOrderRepository orderRepository,
        IOrderShipmentRepository orderShipmentRepository,
        IConfiguration configuration)
    {
        _shiprocketService = shiprocketService;
        _orderService = orderService;
        _orderRepository = orderRepository;
        _orderShipmentRepository = orderShipmentRepository;
        _configuration = configuration;
    }

    [HttpPost("place-order")]
    public async Task<IActionResult> PlaceOrderAsync(
        [FromBody] PlaceOrderRequest request,
        [FromQuery] string? sessionId,
        CancellationToken cancellationToken)
    {
        request.GuestEmail = request.GuestEmail?.Trim();
        if (!string.IsNullOrWhiteSpace(request.GuestPhone))
        {
            request.GuestPhone = StringHelper.GetDigitsOnly(request.GuestPhone);
        }

        if (request.ShippingAddress is not null)
        {
            request.ShippingAddress.PhoneNumber = StringHelper.GetDigitsOnly(request.ShippingAddress.PhoneNumber);
            request.ShippingAddress.RecipientName = request.ShippingAddress.RecipientName?.Trim();
        }

        if (request.BillingAddress is not null)
        {
            request.BillingAddress.PhoneNumber = StringHelper.GetDigitsOnly(request.BillingAddress.PhoneNumber);
            request.BillingAddress.RecipientName = request.BillingAddress.RecipientName?.Trim();
        }

        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        var response = await _orderService.PlaceOrderAsync(userId, sessionId, request, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, response);
    }

    [Authorize(Policy = AuthorizationPolicies.UserOrAdmin)]
    [HttpGet("my-orders/{orderId:guid}")]
    public async Task<IActionResult> GetMyOrderAsync(Guid orderId)
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        if (!userId.HasValue)
        {
            return Unauthorized(new ApiResponse(false, "Unauthorized"));
        }

        var order = await _orderService.GetMyOrderAsync(userId.Value, orderId);
        if (order is null)
        {
            return NotFound(new ApiResponse(false, "Order not found"));
        }

        return Ok(order);
    }

    [Authorize(Policy = AuthorizationPolicies.UserOrAdmin)]
    [HttpGet("my-orders")]
    public async Task<IActionResult> GetMyOrdersAsync(
        [FromQuery] string filter = "All",
        CancellationToken cancellationToken = default)
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        if (!userId.HasValue)
        {
            return Unauthorized(new ApiResponse(false, "Unauthorized"));
        }

        var result = await _orderService.GetMyOrdersAsync(userId.Value, filter, cancellationToken);
        if (!result.IsValidFilter)
        {
            return BadRequest(new ApiResponse(false, "Filter must be All, Processing, Shipped, Delivered, or Cancelled."));
        }

        return Ok(result.Orders);
    }

    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpGet("admin/orders")]
    public async Task<IActionResult> GetOrdersForAdminAsync(
        [FromQuery] string filter = "All",
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _orderService.GetOrdersForAdminAsync(
            pageNumber,
            pageSize,
            filter,
            cancellationToken);
        if (!result.IsValidRequest)
        {
            return BadRequest(new ApiResponse(false,
                "Filter must be All, Processing, Shipped, Delivered, or Cancelled; pageNumber must be positive and pageSize must be between 1 and 100."));
        }

        return Ok(result.Orders);
    }

    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpGet("admin/orders/{orderId:guid}")]
    public async Task<IActionResult> GetOrderDetailsForAdminAsync(Guid orderId)
    {
        var order = await _orderService.GetOrderDetailsForAdminAsync(orderId);
        return order is null
            ? NotFound(new ApiResponse(false, "Order not found"))
            : Ok(order);
    }

    [HttpPost("courier-serviceability")]
    public async Task<IActionResult> CheckCourierServiceabilityAsync(
        [FromBody] CourierServiceabilityRequest request,
        CancellationToken cancellationToken)
    {
        if (request.PickupPostcode is null)
        {
            if (!int.TryParse(
                    _configuration["Shiprocket:PickupPostcode"],
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var configuredPickupPostcode) || configuredPickupPostcode <= 0)
            {
                throw new InvalidOperationException("A valid Shiprocket pickup postcode is not configured.");
            }

            request.PickupPostcode = configuredPickupPostcode;
        }

        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var courierCompany = await _shiprocketService.CheckCourierServiceabilityAsync(
            token,
            request,
            cancellationToken);

        return courierCompany is null ? NotFound(new ApiResponse(false, "Delivery not available for this pincode.")) : Ok(courierCompany);
    }

    [HttpPost("create-shiprocket-order/{orderId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    public async Task<IActionResult> CreateShiprocketOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdWithDetailsAsync(orderId);
        if (order is null)
        {
            return NotFound(new ApiResponse(false, "Order not found"));
        }

        var orderShipment = await _orderShipmentRepository.GetByOrderIdAsync(orderId);
        if (orderShipment is null)
        {
            return NotFound(new ApiResponse(false, "Order shipment not found"));
        }

        var billingAddress = order.Addresses.FirstOrDefault(address => address.AddressType == "Billing")
            ?? order.Addresses.FirstOrDefault(address => address.AddressType == "Shipping");
        var shippingAddress = order.Addresses.FirstOrDefault(address => address.AddressType == "Shipping");
        var payment = order.Payments.FirstOrDefault();
        if (billingAddress is null || shippingAddress is null || payment is null || string.IsNullOrWhiteSpace(payment.Provider))
        {
            return Conflict(new ApiResponse(false, "Order is missing billing/shipping address or payment method data"));
        }

        var request = new CreateCustomOrderRequest
        {
            OrderId = order.OrderNumber,
            OrderDate = order.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            PickupLocation = _configuration["Shiprocket:PickupLocation"] ?? orderShipment.PickupLocation ?? string.Empty,
            CompanyName = _configuration["Shiprocket:CompanyName"] ?? string.Empty,
            BillingCustomerName = billingAddress.RecipientName,
            BillingAddress = billingAddress.AddressLine1,
            BillingAddress2 = billingAddress.AddressLine2,
            BillingCity = billingAddress.City,
            BillingPincode = int.TryParse(billingAddress.PostalCode, out var billingPincode) ? billingPincode : null,
            BillingState = billingAddress.State ?? string.Empty,
            BillingCountry = billingAddress.Country,
            BillingEmail = order.GuestEmail ?? order.User?.Email ?? string.Empty,
            BillingPhone = long.TryParse(billingAddress.PhoneNumber, out var billingPhone) ? billingPhone : null,
            ShippingIsBilling = billingAddress.Id == shippingAddress.Id,
            ShippingCustomerName = shippingAddress.RecipientName,
            ShippingAddress = shippingAddress.AddressLine1,
            ShippingAddress2 = shippingAddress.AddressLine2,
            ShippingCity = shippingAddress.City,
            ShippingPincode = int.TryParse(shippingAddress.PostalCode, out var shippingPincode) ? shippingPincode : null,
            ShippingCountry = shippingAddress.Country,
            ShippingState = shippingAddress.State,
            ShippingPhone = long.TryParse(shippingAddress.PhoneNumber, out var shippingPhone) ? shippingPhone : null,
            OrderItems = order.Items.Select(item => new CreateCustomOrderItemRequest
            {
                Name = item.ProductName,
                Sku = item.ProductSku,
                Units = item.Quantity,
                SellingPrice = (int)Math.Round(item.UnitPrice, MidpointRounding.AwayFromZero),
                Discount = (int)Math.Round(item.DiscountAmount, MidpointRounding.AwayFromZero)
            }).ToList(),
            PaymentMethod = payment.PaymentMethod.ToString(),
            ShippingCharges = (int)Math.Round(order.ShippingAmount, MidpointRounding.AwayFromZero),
            TotalDiscount = (int)Math.Round(order.DiscountAmount, MidpointRounding.AwayFromZero),
            SubTotal = (int)Math.Round(order.Subtotal, MidpointRounding.AwayFromZero),
            Length = orderShipment.LengthCm,
            Breadth = orderShipment.BreadthCm,
            Height = orderShipment.HeightCm,
            Weight = orderShipment.WeightKg
        };

        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.CreateCustomOrderAsync(
            userId,
            token,
            request,
            cancellationToken);

        return Ok(new ApiResponse<object>(
            true,
            "Shiprocket order created successfully.",
            new
            {
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                ShipmentId = response.ShipmentId
            }));
    }

    [HttpPost("ready-to-ship/{orderId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    public async Task<IActionResult> ReadyToShipAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var orderShipment = await _orderShipmentRepository.GetByOrderIdAsync(orderId);
        if (orderShipment is null)
        {
            return NotFound(new ApiResponse(false, "Order shipment not found"));
        }

        if (orderShipment.ShipmentId is null)
        {
            return Conflict(new ApiResponse(false, "Shiprocket shipment has not been created for this order"));
        }

        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(orderShipment.AwbCode))
        {
            var awbRequest = new GenerateAwbRequest
            {
                ShipmentId = orderShipment.ShipmentId,
                CourierId = orderShipment.CourierCompanyId
            };

            await _shiprocketService.GenerateAwbForShipmentAsync(
                token,
                awbRequest,
                cancellationToken);

            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }

        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        var pickupRequest = new RequestShipmentPickupRequest
        {
            ShipmentIds = [orderShipment.ShipmentId.Value]
        };
        await _shiprocketService.RequestShipmentPickupAsync(
            userId,
            token,
            pickupRequest,
            cancellationToken);

        return Ok(new ApiResponse<object>(
            true,
            "Shipment is ready for pickup.",
            new { ShipmentId = orderShipment.ShipmentId.Value }));
    }

    [HttpPost("download-label/{orderId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    public async Task<IActionResult> DownloadLabelAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var orderShipment = await _orderShipmentRepository.GetByOrderIdAsync(orderId);
        if (orderShipment is null)
        {
            return NotFound(new ApiResponse(false, "Order shipment not found"));
        }

        if (orderShipment.ShipmentId is null)
        {
            return Conflict(new ApiResponse(false, "Shiprocket shipment has not been created for this order"));
        }

        if (!string.IsNullOrWhiteSpace(orderShipment.LabelUrl))
        {
            return GetShiprocketPdfFile(orderShipment.LabelUrl, "labels");
        }

        var request = new GenerateLabelRequest { ShipmentIds = [orderShipment.ShipmentId.Value] };
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.GenerateLabelAsync(
            token,
            request,
            cancellationToken);

        return GetShiprocketPdfFile(response.LabelUrl, "labels");
    }

    [HttpPost("download-manifest/{orderId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    public async Task<IActionResult> DownloadManifestAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var orderShipment = await _orderShipmentRepository.GetByOrderIdAsync(orderId);
        if (orderShipment is null)
        {
            return NotFound(new ApiResponse(false, "Order shipment not found"));
        }

        if (orderShipment.ShipmentId is null)
        {
            return Conflict(new ApiResponse(false, "Shiprocket shipment has not been created for this order"));
        }

        if (!string.IsNullOrWhiteSpace(orderShipment.ManifestUrl))
        {
            return GetShiprocketPdfFile(orderShipment.ManifestUrl, "manifests");
        }

        var request = new GenerateLabelRequest { ShipmentIds = [orderShipment.ShipmentId.Value] };
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.GenerateManifestAsync(
            token,
            request,
            cancellationToken);

        return GetShiprocketPdfFile(response.ManifestUrl, "manifests");
    }

    [HttpPost("download-invoice/{orderId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    public async Task<IActionResult> DownloadInvoiceAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var orderShipment = await _orderShipmentRepository.GetByOrderIdAsync(orderId);
        if (orderShipment is null)
        {
            return NotFound(new ApiResponse(false, "Order shipment not found"));
        }

        if (orderShipment.ShiprocketOrderId is null)
        {
            return Conflict(new ApiResponse(false, "Shiprocket order has not been created for this order"));
        }

        if (!string.IsNullOrWhiteSpace(orderShipment.InvoiceUrl))
        {
            return GetShiprocketPdfFile(orderShipment.InvoiceUrl, "invoices");
        }

        var request = new GenerateInvoiceRequest { Ids = [orderShipment.ShiprocketOrderId.Value] };
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.GenerateInvoiceAsync(
            token,
            request,
            cancellationToken);

        return GetShiprocketPdfFile(response.InvoiceUrl, "invoices");
    }

    private IActionResult GetShiprocketPdfFile(string? relativePath, string documentType)
    {
        var expectedPrefix = $"/uploads/shiprocket/{documentType}/";
        if (string.IsNullOrWhiteSpace(relativePath) ||
            !relativePath.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(new ApiResponse(false, $"The {documentType} PDF is not available."));
        }

        var fileName = Path.GetFileName(relativePath);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return NotFound(new ApiResponse(false, $"The {documentType} PDF is not available."));
        }

        var filePath = Path.Combine(
            AppContext.BaseDirectory,
            "uploads",
            "shiprocket",
            documentType,
            fileName);
        if (!System.IO.File.Exists(filePath))
        {
            return NotFound(new ApiResponse(false, $"The {documentType} PDF is not available."));
        }

        var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return File(stream, "application/pdf", fileName);
    }

    [HttpPost("cancel-order/{orderId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    public async Task<IActionResult> CancelOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var orderShipment = await _orderShipmentRepository.GetByOrderIdAsync(orderId);
        if (orderShipment is null)
        {
            return NotFound(new ApiResponse(false, "Order shipment not found"));
        }

        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        if (orderShipment.ShiprocketOrderId is null)
        {
            var wasCancelled = await _orderService.CancelOrderLocallyAsync(
                orderId,
                userId);
            if (!wasCancelled)
            {
                return NotFound(new ApiResponse(false, "Order not found"));
            }

            return Ok(new ApiResponse(true, "Order cancelled successfully."));
        }

        var request = new CancelOrderRequest { Ids = [orderShipment.ShiprocketOrderId.Value] };
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        await _shiprocketService.CancelOrdersAsync(userId, token, request, cancellationToken);

        return Ok(new ApiResponse(true, "Order cancelled successfully."));
    }

    [HttpGet("tracking/shipment/{orderNumber}")]
    public async Task<IActionResult> GetByOrderNumberAsync(
        string orderNumber,
        [FromQuery] string? phoneNumber,
        [FromQuery] string? email,
        CancellationToken cancellationToken)
    {
        orderNumber = orderNumber.Trim();
        if (!orderNumber.StartsWith("ORD-", StringComparison.OrdinalIgnoreCase))
        {
            orderNumber = $"ORD-{orderNumber}";
        }

        var hasPhoneNumber = !string.IsNullOrWhiteSpace(phoneNumber);
        var hasEmail = !string.IsNullOrWhiteSpace(email);
        if (hasPhoneNumber == hasEmail)
        {
            return BadRequest(new ApiResponse(false, "Provide either a phone number or email address, but not both."));
        }

        var normalizedPhoneNumber = hasPhoneNumber ? StringHelper.GetDigitsOnly(phoneNumber) : null;
        if (hasPhoneNumber && string.IsNullOrEmpty(normalizedPhoneNumber))
        {
            return BadRequest(new ApiResponse(false, "Phone number must contain digits."));
        }

        var orderShipment = await _orderShipmentRepository.GetByOrderNumberAsync(orderNumber);
        if (orderShipment is null)
        {
            return NotFound(new ApiResponse(false, "Order shipment not found"));
        }

        var order = orderShipment.Order;
        var customerMatches = hasEmail
            ? new[] { order.GuestEmail, order.User?.Email }.Any(orderEmail =>
                string.Equals(orderEmail?.Trim(), email!.Trim(), StringComparison.OrdinalIgnoreCase))
            : new[] { order.GuestPhoneNumber, order.User?.PhoneNumber }
                .Concat(order.Addresses.Select(address => address.PhoneNumber))
                .Any(orderPhoneNumber =>
                    StringHelper.GetDigitsOnly(orderPhoneNumber) == normalizedPhoneNumber);

        if (!customerMatches)
        {
            return NotFound(new ApiResponse(false, "Order shipment not found"));
        }

        var statusHistory = order.StatusHistory.OrderBy(history => history.CreatedAt).ToList();
        var cancellation = statusHistory.LastOrDefault(history =>
            string.Equals(history.NewStatus, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase));

        if (order.Status == OrderStatus.Cancelled || cancellation is not null)
        {
            return Ok(new OrderTrackingResponse
            {
                OrderNumber = order.OrderNumber,
                OrderStatus = OrderStatus.Cancelled.ToString(),
                ShipmentStatus = ShiprocketShipmentStatus.Cancelled.ToString(),
                TrackingHistory =
                [
                    new OrderTrackingHistoryItem
                    {
                        Title = "Order cancelled",
                        Description = "Your order has been cancelled.",
                        Timestamp = cancellation is null ? "Upcoming" : DateTimeConverter.FormatTimestampInIst(cancellation.CreatedAt),
                        Completed = true
                    }
                ]
            });
        }

        var trackingData = orderShipment.ShipmentId is null
            ? null
            : (await _shiprocketService.GetTrackingThroughShipmentIdAsync(
                await _shiprocketService.GenerateTokenAsync(cancellationToken),
                orderShipment.ShipmentId.Value,
                cancellationToken)).TrackingData;

        var shipmentTrack = trackingData?.ShipmentTrack?.FirstOrDefault();
        var activities = trackingData?.ShipmentTrackActivities ?? [];
        var milestones = new[]
        {
            (Status: OrderStatus.Confirmed, Title: "Order confirmed", Description: "We received your order and started preparing it."),
            (Status: OrderStatus.ReadyToShip, Title: "Packed with care", Description: "Your jewellery is packed and ready to ship."),
            (Status: OrderStatus.Shipped, Title: "In transit", Description: "Your parcel has left the dispatch centre."),
            (Status: OrderStatus.OutForDelivery, Title: "Out for delivery", Description: "The courier will bring your order to you."),
            (Status: OrderStatus.Delivered, Title: "Delivered", Description: "Your order has arrived safely.")
        };
        var completedThroughIndex = Array.FindIndex(milestones, milestone => milestone.Status == order.Status);
        for (var index = 0; index < milestones.Length; index++)
        {
            if (statusHistory.Any(history =>
                    string.Equals(history.NewStatus, milestones[index].Status.ToString(), StringComparison.OrdinalIgnoreCase)))
            {
                completedThroughIndex = Math.Max(completedThroughIndex, index);
            }
        }

        return Ok(new OrderTrackingResponse
        {
            OrderNumber = order.OrderNumber,
            OrderStatus = order.Status.ToString(),
            ShipmentStatus = shipmentTrack?.CurrentStatus ?? orderShipment.ShipmentStatus.ToString(),
            EstimatedDelivery = trackingData?.Etd
                ?? shipmentTrack?.EstimatedDeliveryDate
                ?? orderShipment.EstimatedDeliveryDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Carrier = shipmentTrack?.CourierName ?? orderShipment.CourierName,
            LastUpdateLocation = activities.FirstOrDefault()?.Location,
            TrackingHistory = milestones
                .Select((milestone, index) =>
                {
                    var statusEntry = statusHistory.LastOrDefault(history =>
                        string.Equals(history.NewStatus, milestone.Status.ToString(), StringComparison.OrdinalIgnoreCase));
                    var completed = index <= completedThroughIndex;

                    return new OrderTrackingHistoryItem
                    {
                        Title = milestone.Title,
                        Description = milestone.Description,
                        Timestamp = statusEntry is not null
                            ? DateTimeConverter.FormatTimestampInIst(statusEntry.CreatedAt)
                            : completed ? "--" : "Upcoming",
                        Completed = completed
                    };
                })
                .ToList()
        });
    }

}
