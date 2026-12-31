using Elephanta.Application.Features.Payments.DTOs;
using Elephanta.Application.Features.Payments.Interfaces;
using Elephanta.Application.Features.Orders.Interfaces;
using Elephanta.API.Helpers;
using Elephanta.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elephanta.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class PaymentController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly IOrderService _orderService;

    public PaymentController(
        IPaymentService paymentService,
        IOrderService orderService)
    {
        _paymentService = paymentService;
        _orderService = orderService;
    }

    [HttpPost("verify-signature")]
    public async Task<ActionResult<VerifyPaymentSignatureResponse>> VerifyPaymentSignature(
        [FromBody] VerifyPaymentSignatureRequest request,
        CancellationToken cancellationToken)
    {
        var isValid = await _paymentService.VerifyPaymentSignature(
            request.OrderId,
            request.PaymentId,
            request.Signature);

        if (!isValid)
        {
            return Ok(new VerifyPaymentSignatureResponse { IsValid = false });
        }

        var confirmed = await _orderService.ConfirmPrepaidPaymentAsync(
            request.OrderId,
            request.PaymentId,
            request.Signature,
            cancellationToken);
        if (!confirmed)
        {
            return Conflict(new VerifyPaymentSignatureResponse { IsValid = true });
        }

        return Ok(new VerifyPaymentSignatureResponse { IsValid = isValid });
    }

    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpPost("{id:guid}/refund")]
    public async Task<IActionResult> RefundPayment(
        Guid id,
        [FromBody] RazorPaymentRefundRequest request,
        CancellationToken cancellationToken)
    {
        var changedByUserId = ClaimsHelper.GetUserIdFromClaims(User);
        var result = await _paymentService.RefundPaymentAsync(
            id,
            request.Amount,
            changedByUserId,
            cancellationToken);
        return result.Outcome switch
        {
            PaymentRefundOutcome.Succeeded => Ok(result.Refund),
            PaymentRefundOutcome.InvalidRequest => BadRequest(new { Message = result.Message }),
            PaymentRefundOutcome.PaymentNotFound => NotFound(new { Message = result.Message }),
            PaymentRefundOutcome.Conflict => Conflict(new { Message = result.Message }),
            PaymentRefundOutcome.ProviderFailure => StatusCode(
                StatusCodes.Status502BadGateway,
                new { Message = result.Message }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }
}
