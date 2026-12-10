using Elephanta.Application.Features.Payments.DTOs;
using Elephanta.Application.Features.Payments.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Elephanta.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class PaymentController : ControllerBase
{
    private readonly IRazorPaymentService _razorPaymentService;

    public PaymentController(IRazorPaymentService razorPaymentService)
    {
        _razorPaymentService = razorPaymentService;
    }

    [HttpPost("verify-signature")]
    public async Task<ActionResult<VerifyPaymentSignatureResponse>> VerifyPaymentSignature(
        [FromBody] VerifyPaymentSignatureRequest request)
    {
        var isValid = await _razorPaymentService.VerifyPaymentSignature(
            request.OrderId,
            request.PaymentId,
            request.Signature);

        return Ok(new VerifyPaymentSignatureResponse { IsValid = isValid });
    }
}
