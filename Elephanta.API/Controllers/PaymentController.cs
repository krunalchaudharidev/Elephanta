using Elephanta.Application.Features.Payments.DTOs;
using Elephanta.Application.Features.Payments.Interfaces;
using Elephanta.Application.Features.Orders.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Elephanta.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class PaymentController : ControllerBase
{
    private readonly IRazorPaymentService _razorPaymentService;
    private readonly IOrderService _orderService;

    public PaymentController(IRazorPaymentService razorPaymentService, IOrderService orderService)
    {
        _razorPaymentService = razorPaymentService;
        _orderService = orderService;
    }

    [HttpPost("verify-signature")]
    public async Task<ActionResult<VerifyPaymentSignatureResponse>> VerifyPaymentSignature(
        [FromBody] VerifyPaymentSignatureRequest request,
        CancellationToken cancellationToken)
    {
        var isValid = await _razorPaymentService.VerifyPaymentSignature(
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
}
