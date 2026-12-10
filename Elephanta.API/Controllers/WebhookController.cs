using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Elephanta.Application.Common;
using Elephanta.Application.Features.Authentication.Interfaces;
using Elephanta.Application.Features.Orders.Interfaces;
using Elephanta.Application.Features.Payments.Interfaces;
using Elephanta.Application.Features.Shipments.Interfaces;
using Elephanta.Application.Features.Shiprocket.DTOs;
using Elephanta.Domain.Entities;
using Elephanta.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elephanta.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WebhookController : ControllerBase
{
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderShipmentRepository _orderShipmentRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IUserRepository _userRepository;
    private readonly IConfiguration _configuration;

    public WebhookController(
        IOrderRepository orderRepository,
        IOrderShipmentRepository orderShipmentRepository,
        IPaymentRepository paymentRepository,
        IUserRepository userRepository,
        IConfiguration configuration)
    {
        _orderRepository = orderRepository;
        _orderShipmentRepository = orderShipmentRepository;
        _paymentRepository = paymentRepository;
        _userRepository = userRepository;
        _configuration = configuration;
    }

    [HttpPost("shiprocket")]
    [AllowAnonymous]
    public async Task<IActionResult> ShiprocketAsync([FromBody] ShiprocketWebhookRequest payload)
    {
        var orderShipment = !string.IsNullOrWhiteSpace(payload.ChannelOrderId)
            ? await _orderShipmentRepository.GetByOrderNumberAsync(payload.ChannelOrderId)
            : null;

        if (orderShipment is null &&
            long.TryParse(payload.OrderId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var shiprocketOrderId))
        {
            orderShipment = await _orderShipmentRepository.GetByShiprocketOrderIdAsync(shiprocketOrderId);
        }

        if (orderShipment is null)
        {
            return NotFound(new ApiResponse(false, "Order shipment not found."));
        }

        if (!TryParseShipmentStatus(payload, out var shipmentStatus))
        {
            return BadRequest(new ApiResponse(false, "A supported shipment status is required."));
        }
        var orderStatus = MapToOrderStatus(shipmentStatus);

        var order = await _orderRepository.GetByIdWithDetailsAsync(orderShipment.OrderId);
        if (order is null)
        {
            return NotFound(new ApiResponse(false, "Order not found."));
        }

        var previousStatus = order.Status;
        var adminEmail = _configuration["Registration:AdminUser:Email"] ?? "admin@elephanta.local";
        var adminUser = await _userRepository.GetByEmailWithRolesAsync(adminEmail);
        order.Status = orderStatus;
        order.StatusHistory.Add(new OrderStatusHistory
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            PreviousStatus = previousStatus.ToString(),
            NewStatus = orderStatus.ToString(),
            Note = $"Shipment status updated by Shiprocket webhook: {shipmentStatus}.",
            ChangedByUserId = adminUser?.Id,
            CreatedAt = DateTime.UtcNow
        });

        orderShipment.ShipmentStatus = shipmentStatus;
        orderShipment.AwbCode = GetAwbCode(payload.Awb) ?? orderShipment.AwbCode;
        orderShipment.CourierName = payload.CourierName ?? orderShipment.CourierName;
        orderShipment.EstimatedDeliveryDate = DateTimeConverter.ParseShiprocketTimestamp(payload.EstimatedDeliveryTime)
            ?? orderShipment.EstimatedDeliveryDate;

        if (shipmentStatus == ShiprocketShipmentStatus.Delivered)
        {
            orderShipment.DeliveredAt = DateTimeConverter.ParseShiprocketTimestamp(payload.CurrentTimestamp)
                ?? orderShipment.DeliveredAt
                ?? DateTimeOffset.UtcNow;
        }

        orderShipment.LastWebhookPayload = JsonSerializer.Serialize(payload);
        orderShipment.UpdatedAt = DateTime.UtcNow;
        await _orderShipmentRepository.UpdateAsync(orderShipment);
        await _orderRepository.UpdateAsync(order);

        return Ok(new ApiResponse(true, "Shiprocket webhook processed successfully."));
    }

    [HttpPost("razorpay")]
    [AllowAnonymous]
    public async Task<IActionResult> RazorpayAsync(CancellationToken cancellationToken)
    {
        var webhookSecret = _configuration["Razorpay:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(webhookSecret))
        {
            throw new InvalidOperationException("Razorpay webhook secret is not configured.");
        }

        using var reader = new StreamReader(Request.Body, Encoding.UTF8, false, 1024, true);
        var rawBody = await reader.ReadToEndAsync(cancellationToken);
        var signature = Request.Headers["X-Razorpay-Signature"].ToString();
        if (!IsValidRazorpayWebhookSignature(rawBody, signature, webhookSecret))
        {
            return Unauthorized(new ApiResponse(false, "Invalid Razorpay webhook signature."));
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(rawBody);
        }
        catch (JsonException)
        {
            return BadRequest(new ApiResponse(false, "Invalid Razorpay webhook payload."));
        }

        using (document)
        {
            var root = document.RootElement;
            var eventName = ReadString(root, "event");
            if (eventName is not ("payment.captured" or "payment.failed" or "order.paid"))
            {
                return Ok(new ApiResponse(true, "Razorpay event ignored."));
            }

            var payload = ReadProperty(root, "payload");
            var paymentEntity = ReadEntity(payload, "payment");
            var orderEntity = ReadEntity(payload, "order");
            var providerOrderId = ReadString(paymentEntity, "order_id") ?? ReadString(orderEntity, "id");
            if (string.IsNullOrWhiteSpace(providerOrderId))
            {
                return BadRequest(new ApiResponse(false, "Razorpay order ID is missing from the event."));
            }

            var payment = await _paymentRepository.GetByProviderOrderIdAsync(providerOrderId);
            if (payment is null)
            {
                return NotFound(new ApiResponse(false, "Payment record not found for Razorpay order."));
            }

            var provider = ReadString(paymentEntity, "method");
            if (!string.IsNullOrWhiteSpace(provider))
            {
                payment.Provider = provider;
            }

            var providerPaymentId = ReadString(paymentEntity, "id") ?? ReadString(orderEntity, "payment_id");
            if (!string.IsNullOrWhiteSpace(providerPaymentId))
            {
                payment.ProviderReference = providerPaymentId;
            }

            var isPaid = eventName is "payment.captured" or "order.paid";
            if (isPaid)
            {
                payment.Status = PaymentStatus.Paid;
                payment.PaidAt ??= DateTime.UtcNow;
                payment.FailureReason = null;
            }
            else if (payment.Status != PaymentStatus.Paid)
            {
                payment.Status = PaymentStatus.Failed;
                var failureReason = ReadString(paymentEntity, "error_description");
                if (string.IsNullOrWhiteSpace(failureReason))
                {
                    failureReason = ReadString(paymentEntity, "error_code");
                }

                if (string.IsNullOrWhiteSpace(failureReason))
                {
                    failureReason = ReadString(paymentEntity, "error_reason");
                }

                failureReason = string.IsNullOrWhiteSpace(failureReason) ? "Payment failed." : failureReason;
                payment.FailureReason = failureReason.Length > 1000 ? failureReason[..1000] : failureReason;
            }

            await _paymentRepository.UpdateAsync(payment);

            if (isPaid)
            {
                var order = await _orderRepository.GetByIdWithDetailsAsync(payment.OrderId);
                if (order is null)
                {
                    return NotFound(new ApiResponse(false, "Order not found for Razorpay payment."));
                }

                if (order.Status == OrderStatus.Pending)
                {
                    var previousStatus = order.Status;
                    order.Status = OrderStatus.Confirmed;
                    order.StatusHistory.Add(new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = order.Id,
                        PreviousStatus = previousStatus.ToString(),
                        NewStatus = order.Status.ToString(),
                        Note = $"Order confirmed by Razorpay event: {eventName}.",
                        CreatedAt = DateTime.UtcNow
                    });
                    await _orderRepository.UpdateAsync(order);
                }
            }

            return Ok(new ApiResponse(true, "Razorpay payment webhook processed successfully."));
        }
    }

    private static bool IsValidRazorpayWebhookSignature(string rawBody, string signature, string secret)
    {
        if (signature.Length != 64)
        {
            return false;
        }

        byte[] providedSignature;
        try
        {
            providedSignature = Convert.FromHexString(signature);
        }
        catch (FormatException)
        {
            return false;
        }

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var expectedSignature = hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody));
        return CryptographicOperations.FixedTimeEquals(expectedSignature, providedSignature);
    }

    private static JsonElement ReadProperty(JsonElement element, string propertyName)
    {
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(propertyName, out var value)
            ? value
            : default;
    }

    private static JsonElement ReadEntity(JsonElement element, string propertyName)
    {
        return ReadProperty(ReadProperty(element, propertyName), "entity");
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        var value = ReadProperty(element, propertyName);
        return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private static string? GetAwbCode(JsonElement awb)
    {
        return awb.ValueKind switch
        {
            JsonValueKind.String => awb.GetString(),
            JsonValueKind.Number => awb.ToString(),
            _ => null
        };
    }

    private static bool TryParseShipmentStatus(
        ShiprocketWebhookRequest payload,
        out ShiprocketShipmentStatus shipmentStatus)
    {
        var statusId = payload.ShipmentStatusId ?? payload.CurrentStatusId;
        if (statusId.HasValue && Enum.IsDefined(typeof(ShiprocketShipmentStatus), statusId.Value))
        {
            shipmentStatus = (ShiprocketShipmentStatus)statusId.Value;
            return true;
        }

        var statusName = payload.ShipmentStatus ?? payload.CurrentStatus;
        if (!string.IsNullOrWhiteSpace(statusName))
        {
            var normalizedStatusName = new string(statusName.Where(char.IsLetterOrDigit).ToArray());
            foreach (var candidate in Enum.GetValues<ShiprocketShipmentStatus>())
            {
                var normalizedCandidate = new string(candidate.ToString().Where(char.IsLetterOrDigit).ToArray());
                if (string.Equals(normalizedCandidate, normalizedStatusName, StringComparison.OrdinalIgnoreCase))
                {
                    shipmentStatus = candidate;
                    return true;
                }
            }
        }

        shipmentStatus = default;
        return false;
    }

    private static OrderStatus MapToOrderStatus(ShiprocketShipmentStatus shipmentStatus)
    {
        return shipmentStatus switch
        {
            ShiprocketShipmentStatus.Pending => OrderStatus.Pending,
            ShiprocketShipmentStatus.AwbAssigned or
            ShiprocketShipmentStatus.LabelGenerated or
            ShiprocketShipmentStatus.PickupScheduled or
            ShiprocketShipmentStatus.PickupQueued or
            ShiprocketShipmentStatus.ManifestGenerated or
            ShiprocketShipmentStatus.PickupError or
            ShiprocketShipmentStatus.PickupRescheduled or
            ShiprocketShipmentStatus.OutForPickup or
            ShiprocketShipmentStatus.PickupException => OrderStatus.ReadyToShip,
            ShiprocketShipmentStatus.Shipped or
            ShiprocketShipmentStatus.InTransit or
            ShiprocketShipmentStatus.Undelivered or
            ShiprocketShipmentStatus.Delayed or
            ShiprocketShipmentStatus.PartialDelivered or
            ShiprocketShipmentStatus.Lost or
            ShiprocketShipmentStatus.Destroyed or
            ShiprocketShipmentStatus.Damaged => OrderStatus.Shipped,
            ShiprocketShipmentStatus.OutForDelivery => OrderStatus.OutForDelivery,
            ShiprocketShipmentStatus.Delivered or
            ShiprocketShipmentStatus.Fulfilled => OrderStatus.Delivered,
            ShiprocketShipmentStatus.Cancelled or
            ShiprocketShipmentStatus.CancellationRequested => OrderStatus.Cancelled,
            ShiprocketShipmentStatus.RtoInitiated or
            ShiprocketShipmentStatus.RtoAcknowledged or
            ShiprocketShipmentStatus.RtoDelivered => OrderStatus.Returned,
            ShiprocketShipmentStatus.ReachedAtDestinationHub or
            ShiprocketShipmentStatus.PickedUp => OrderStatus.Shipped,
            _ => OrderStatus.Processing
        };
    }
}
