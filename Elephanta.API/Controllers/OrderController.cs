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
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        var response = await _orderService.PlaceOrderAsync(userId, sessionId, request, cancellationToken);

        return CreatedAtAction(nameof(PlaceOrderAsync), new { id = response.OrderId }, response);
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

        return courierCompany is null ? NotFound(new ApiResponse(false, "Courier company not found")) : Ok(courierCompany);
    }

    [HttpPost("create-shiprocket-order")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    public async Task<IActionResult> CreateShiprocketOrderAsync(
        [FromQuery] Guid orderId,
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
            PaymentMethod = payment.PaymentMethod,
            ShippingCharges = (int)Math.Round(order.ShippingAmount, MidpointRounding.AwayFromZero),
            TotalDiscount = (int)Math.Round(order.DiscountAmount, MidpointRounding.AwayFromZero),
            SubTotal = (int)Math.Round(order.Subtotal, MidpointRounding.AwayFromZero),
            Length = orderShipment.LengthCm,
            Breadth = orderShipment.BreadthCm,
            Height = orderShipment.HeightCm,
            Weight = orderShipment.WeightKg
        };

        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.CreateCustomOrderAsync(
            token,
            request,
            cancellationToken);

        return Ok(response);
    }

    [HttpPost("generate-awb")]
    public async Task<IActionResult> GenerateAwbAsync(
        [FromBody] GenerateAwbRequest request,
        CancellationToken cancellationToken)
    {
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.GenerateAwbForShipmentAsync(
            token,
            request,
            cancellationToken);

        return Ok(response);
    }

    [HttpPost("request-shipment")]
    public async Task<IActionResult> RequestShipmentAsync(
        [FromBody] RequestShipmentPickupRequest request,
        CancellationToken cancellationToken)
    {
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.RequestShipmentPickupAsync(
            token,
            request,
            cancellationToken);

        return Ok(response);
    }

    [HttpPost("generate-label")]
    public async Task<IActionResult> GenerateLabelAsync(
        [FromBody] GenerateLabelRequest request,
        CancellationToken cancellationToken)
    {
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.GenerateLabelAsync(
            token,
            request,
            cancellationToken);

        return Ok(response);
    }

    [HttpPost("generate-manifest")]
    public async Task<IActionResult> GenerateManifestAsync(
        [FromBody] GenerateLabelRequest request,
        CancellationToken cancellationToken)
    {
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.GenerateManifestAsync(
            token,
            request,
            cancellationToken);

        return Ok(response);
    }

    [HttpPost("generate-invoice")]
    public async Task<IActionResult> GenerateInvoiceAsync(
        [FromBody] GenerateInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.GenerateInvoiceAsync(
            token,
            request,
            cancellationToken);

        return Ok(response);
    }

    [HttpPost("cancel-order")]
    public async Task<IActionResult> CancelOrderAsync(
        [FromBody] CancelOrderRequest request,
        CancellationToken cancellationToken)
    {
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        await _shiprocketService.CancelOrdersAsync(token, request, cancellationToken);

        return NoContent();
    }

    [HttpPost("cancel-shipment")]
    public async Task<IActionResult> CancelShipmentAsync(
        [FromBody] CancelShipmentRequest request,
        CancellationToken cancellationToken)
    {
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.CancelShipmentAsync(
            token,
            request,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("tracking/awb/{awbCode}")]
    public async Task<IActionResult> GetTrackingThroughAwbAsync(
        string awbCode,
        CancellationToken cancellationToken)
    {
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.GetTrackingThroughAwbAsync(
            token,
            awbCode,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("tracking/shipment/{shipmentId:long}")]
    public async Task<IActionResult> GetTrackingThroughShipmentIdAsync(
        long shipmentId,
        CancellationToken cancellationToken)
    {
        var token = await _shiprocketService.GenerateTokenAsync(cancellationToken);
        var response = await _shiprocketService.GetTrackingThroughShipmentIdAsync(
            token,
            shipmentId,
            cancellationToken);

        return Ok(response);
    }
}
