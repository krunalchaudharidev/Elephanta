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
    private readonly IOrderShipmentRepository _orderShipmentRepository;
    private readonly IConfiguration _configuration;

    public OrderController(
        IShiprocketService shiprocketService,
        IOrderService orderService,
        IOrderShipmentRepository orderShipmentRepository,
        IConfiguration configuration)
    {
        _shiprocketService = shiprocketService;
        _orderService = orderService;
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

    [AllowAnonymous]
    [HttpPost("{orderId:guid}/return-requests")]
    public async Task<IActionResult> CreateReturnRequestAsync(
        Guid orderId,
        [FromBody] CreateReturnRequest request,
        CancellationToken cancellationToken)
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        var result = await _orderService.CreateReturnRequestAsync(
            orderId,
            userId,
            request,
            cancellationToken);

        if (result.ReturnRequest is null)
        {
            if (result.Error is null)
            {
                return NotFound(new ApiResponse(false, "Order not found"));
            }

            return result.IsConflict
                ? Conflict(new ApiResponse(false, result.Error))
                : BadRequest(new ApiResponse(false, result.Error));
        }

        return StatusCode(StatusCodes.Status201Created, new ApiResponse<object>(
            true,
            "Return request submitted successfully.",
            new
            {
                result.ReturnRequest.Id,
                result.ReturnRequest.ReturnNumber,
                Status = result.ReturnRequest.Status.ToString()
            }));
    }

    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpGet("admin/return-requests")]
    public async Task<IActionResult> GetReturnRequestsAsync(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        var skip = ((long)pageNumber - 1) * pageSize;
        if (pageNumber < 1 || pageSize < 1 || pageSize > 100 || skip > int.MaxValue)
        {
            return BadRequest(new ApiResponse(false, "pageNumber must be positive and pageSize must be between 1 and 100."));
        }

        ReturnRequestStatus? returnRequestStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ReturnRequestStatus>(status.Trim(), true, out var parsedStatus) ||
                !Enum.IsDefined(parsedStatus))
            {
                return BadRequest(new ApiResponse(false, "Status must be Requested, PartiallyApproved, Approved, PickupScheduled, Received, Refunded, or Rejected."));
            }

            returnRequestStatus = parsedStatus;
        }

        var response = await _orderService.GetReturnRequestsAsync(
            pageNumber,
            pageSize,
            returnRequestStatus,
            cancellationToken);

        return Ok(response);
    }

    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpPost("admin/return-requests/{returnRequestId:guid}/accept")]
    public async Task<IActionResult> AcceptReturnRequestAsync(
        Guid returnRequestId,
        CancellationToken cancellationToken)
    {
        var changedByUserId = ClaimsHelper.GetUserIdFromClaims(User);
        var result = await _orderService.AcceptReturnRequestAsync(
            returnRequestId,
            changedByUserId,
            cancellationToken);
        if (result.Response is null)
        {
            if (result.IsNotFound)
            {
                return NotFound(new ApiResponse(false, result.Error));
            }

            return result.IsConflict
                ? Conflict(new ApiResponse(false, result.Error))
                : BadRequest(new ApiResponse(false, result.Error));
        }

        return Ok(new ApiResponse<AcceptReturnRequestResponse>(
            true,
            "Return request accepted and Shiprocket return order created.",
            result.Response));
    }

    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpPost("admin/return-requests/{returnRequestId:guid}/reject")]
    public async Task<IActionResult> RejectReturnRequestAsync(
        Guid returnRequestId,
        [FromBody] RejectReturnRequest request,
        CancellationToken cancellationToken)
    {
        var changedByUserId = ClaimsHelper.GetUserIdFromClaims(User);
        var result = await _orderService.RejectReturnRequestAsync(
            returnRequestId,
            request,
            changedByUserId,
            cancellationToken);
        if (result.Response is null)
        {
            if (result.IsNotFound)
            {
                return NotFound(new ApiResponse(false, result.Error));
            }

            return result.IsConflict
                ? Conflict(new ApiResponse(false, result.Error))
                : BadRequest(new ApiResponse(false, result.Error));
        }

        return Ok(new ApiResponse<RejectReturnRequestResponse>(
            true,
            "Return request rejected.",
            result.Response));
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
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        var result = await _orderService.CreateShiprocketOrderAsync(orderId, userId, cancellationToken);
        if (result.Response is null)
        {
            if (result.IsNotFound)
            {
                return NotFound(new ApiResponse(false, result.Error));
            }

            return result.IsConflict
                ? Conflict(new ApiResponse(false, result.Error))
                : BadRequest(new ApiResponse(false, result.Error));
        }

        return Ok(new ApiResponse<object>(
            true,
            "Shiprocket order created successfully.",
            result.Response));
    }

    [HttpPost("ready-to-ship/{orderId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    public async Task<IActionResult> ReadyToShipAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        var result = await _orderService.ReadyToShipAsync(orderId, userId, cancellationToken);
        if (result.ShipmentId is null)
        {
            if (result.IsNotFound)
            {
                return NotFound(new ApiResponse(false, result.Error));
            }

            return result.IsConflict
                ? Conflict(new ApiResponse(false, result.Error))
                : BadRequest(new ApiResponse(false, result.Error));
        }

        return Ok(new ApiResponse<object>(
            true,
            "Shipment is ready for pickup.",
            new { ShipmentId = result.ShipmentId.Value }));
    }

    [HttpPost("ready-to-ship/return/{returnRequestId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    public async Task<IActionResult> ReadyToShipReturnAsync(
        Guid returnRequestId,
        CancellationToken cancellationToken)
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        var result = await _orderService.ReadyToShipReturnAsync(returnRequestId, userId, cancellationToken);
        if (result.ShipmentId is null)
        {
            if (result.IsNotFound)
            {
                return NotFound(new ApiResponse(false, result.Error));
            }

            return result.IsConflict
                ? Conflict(new ApiResponse(false, result.Error))
                : BadRequest(new ApiResponse(false, result.Error));
        }

        return Ok(new ApiResponse<object>(
            true,
            "Return shipment is ready for pickup.",
            new { ShipmentId = result.ShipmentId.Value }));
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
        var result = await _orderService.GetByOrderNumberAsync(
            orderNumber,
            phoneNumber,
            email,
            cancellationToken);
        if (result.Response is null)
        {
            return result.IsBadRequest
                ? BadRequest(new ApiResponse(false, result.Error))
                : NotFound(new ApiResponse(false, result.Error));
        }

        return Ok(result.Response);
    }

}
