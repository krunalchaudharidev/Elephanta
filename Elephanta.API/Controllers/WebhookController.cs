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
    private readonly IReturnRequestRepository _returnRequestRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IOrderService _orderService;
    private readonly IUserRepository _userRepository;
    private readonly IConfiguration _configuration;

    public WebhookController(
        IOrderRepository orderRepository,
        IOrderShipmentRepository orderShipmentRepository,
        IReturnRequestRepository returnRequestRepository,
        IPaymentRepository paymentRepository,
        IOrderService orderService,
        IUserRepository userRepository,
        IConfiguration configuration)
    {
        _orderRepository = orderRepository;
        _orderShipmentRepository = orderShipmentRepository;
        _returnRequestRepository = returnRequestRepository;
        _paymentRepository = paymentRepository;
        _orderService = orderService;
        _userRepository = userRepository;
        _configuration = configuration;
    }

    [HttpPost("shiprocket")]
    [AllowAnonymous]
    public async Task<IActionResult> ShiprocketAsync(
        [FromBody] ShiprocketWebhookRequest payload,
        CancellationToken cancellationToken)
    {
        var returnResult = await ProcessReturnOrderWebhookAsync(payload, cancellationToken);
        if (returnResult is not null)
        {
            return returnResult;
        }

        return await ProcessOrderWebhookAsync(payload, cancellationToken);
    }

    private async Task<IActionResult?> ProcessReturnOrderWebhookAsync(
        ShiprocketWebhookRequest payload,
        CancellationToken cancellationToken)
    {
        var returnShipment = !string.IsNullOrWhiteSpace(payload.ChannelOrderId)
            ? await _returnRequestRepository.GetReturnShipmentByReturnNumberAsync(
                payload.ChannelOrderId,
                cancellationToken)
            : null;

        if (returnShipment is null &&
            long.TryParse(payload.OrderId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var returnShiprocketOrderId))
        {
            returnShipment = await _returnRequestRepository.GetReturnShipmentByShiprocketOrderIdAsync(
                returnShiprocketOrderId,
                cancellationToken);
        }

        if (returnShipment is null)
        {
            return null;
        }

        if (!TryParseShipmentStatus(payload, out var returnShipmentStatus))
        {
            return BadRequest(new ApiResponse(false, "A supported shipment status is required."));
        }

        var now = DateTime.UtcNow;
        returnShipment.ShipmentStatus = returnShipmentStatus;
        returnShipment.AwbCode = GetAwbCode(payload.Awb) ?? returnShipment.AwbCode;
        returnShipment.CourierName = payload.CourierName ?? returnShipment.CourierName;
        returnShipment.EstimatedDeliveryDate = DateTimeConverter.ParseShiprocketTimestamp(payload.EstimatedDeliveryTime)
            ?? returnShipment.EstimatedDeliveryDate;
        returnShipment.LastWebhookPayload = JsonSerializer.Serialize(payload);
        returnShipment.UpdatedAt = now;

        if (returnShipmentStatus is ShiprocketShipmentStatus.PickupScheduled or
            ShiprocketShipmentStatus.OutForPickup or
            ShiprocketShipmentStatus.PickedUp)
        {
            returnShipment.IsPickupScheduled = true;
            returnShipment.PickupScheduledDate = DateTimeConverter.ParseShiprocketTimestamp(payload.CurrentTimestamp)
                ?? returnShipment.PickupScheduledDate
                ?? DateTimeOffset.UtcNow;
        }

        if (returnShipmentStatus is ShiprocketShipmentStatus.Delivered or ShiprocketShipmentStatus.Fulfilled)
        {
            returnShipment.DeliveredAt = DateTimeConverter.ParseShiprocketTimestamp(payload.CurrentTimestamp)
                ?? returnShipment.DeliveredAt
                ?? DateTimeOffset.UtcNow;
        }

        var nextReturnStatus = MapToReturnRequestStatus(returnShipmentStatus);
        var returnRequest = returnShipment.ReturnRequest;
        if (nextReturnStatus.HasValue &&
            returnRequest.Status is not (ReturnRequestStatus.Rejected or ReturnRequestStatus.Refunded) &&
            returnRequest.Status != nextReturnStatus.Value)
        {
            var previousReturnStatus = returnRequest.Status;
            returnRequest.Status = nextReturnStatus.Value;
            var returnWebhookAdminEmail = _configuration["Registration:AdminUser:Email"] ?? "admin@elephanta.local";
            var returnWebhookAdminUser = await _userRepository.GetByEmailWithRolesAsync(returnWebhookAdminEmail);
            returnRequest.StatusHistories.Add(new ReturnStatusHistory
            {
                Id = Guid.NewGuid(),
                ReturnRequestId = returnRequest.Id,
                PreviousStatus = previousReturnStatus.ToString(),
                NewStatus = returnRequest.Status.ToString(),
                Note = $"Return status updated by Shiprocket webhook: {returnShipmentStatus}.",
                ChangedByUserId = returnWebhookAdminUser?.Id,
                CreatedAt = now
            });
        }

        await _returnRequestRepository.UpdateReturnShipmentAsync(returnShipment, cancellationToken);
        return Ok(new ApiResponse(true, "Shiprocket return webhook processed successfully."));
    }

    private async Task<IActionResult> ProcessOrderWebhookAsync(
        ShiprocketWebhookRequest payload,
        CancellationToken cancellationToken)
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

            var providerPaymentId = ReadString(paymentEntity, "id") ?? ReadString(orderEntity, "payment_id");
            var isPaid = eventName is "payment.captured" or "order.paid";
            if (isPaid)
            {
                if (string.IsNullOrWhiteSpace(providerPaymentId))
                {
                    return BadRequest(new ApiResponse(false, "Razorpay payment ID is missing from the event."));
                }

                var confirmed = await _orderService.ConfirmPrepaidPaymentAsync(
                    providerOrderId,
                    providerPaymentId,
                    cancellationToken: cancellationToken);
                if (!confirmed)
                {
                    return Conflict(new ApiResponse(false, "Razorpay payment could not be confirmed."));
                }

                return Ok(new ApiResponse(true, "Razorpay payment webhook processed successfully."));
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

            if (!string.IsNullOrWhiteSpace(providerPaymentId))
            {
                payment.ProviderReference = providerPaymentId;
            }

            if (payment.Status != PaymentStatus.Paid)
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

    private static ReturnRequestStatus? MapToReturnRequestStatus(ShiprocketShipmentStatus shipmentStatus)
    {
        return shipmentStatus switch
        {
            ShiprocketShipmentStatus.PickupScheduled or
            ShiprocketShipmentStatus.OutForPickup or
            ShiprocketShipmentStatus.PickedUp or
            ShiprocketShipmentStatus.Shipped or
            ShiprocketShipmentStatus.InTransit or
            ShiprocketShipmentStatus.ReachedAtDestinationHub or
            ShiprocketShipmentStatus.OutForDelivery => ReturnRequestStatus.PickupScheduled,
            ShiprocketShipmentStatus.Delivered or ShiprocketShipmentStatus.Fulfilled => ReturnRequestStatus.Received,
            _ => null
        };
    }
}
