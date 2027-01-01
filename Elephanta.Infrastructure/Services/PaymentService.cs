using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Elephanta.Application.Features.Payments.DTOs;
using Elephanta.Application.Features.Payments.Interfaces;
using Elephanta.Application.Features.Orders.Interfaces;
using Elephanta.Domain.Entities;
using Elephanta.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace Elephanta.Infrastructure.Services;

public sealed class PaymentService : IPaymentService
{
    private static readonly HttpClient HttpClient = new();
    private readonly IConfiguration _configuration;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IPaymentRefundRepository _paymentRefundRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IReturnRequestRepository _returnRequestRepository;

    public PaymentService(
        IConfiguration configuration,
        IPaymentRepository paymentRepository,
        IPaymentRefundRepository paymentRefundRepository,
        IOrderRepository orderRepository,
        IReturnRequestRepository returnRequestRepository)
    {
        _configuration = configuration;
        _paymentRepository = paymentRepository;
        _paymentRefundRepository = paymentRefundRepository;
        _orderRepository = orderRepository;
        _returnRequestRepository = returnRequestRepository;
    }

    public async Task<RazorPaymentOrderResponse> CreateOrderAsync(
        decimal amount,
        string currency,
        string receipt,
        IReadOnlyDictionary<string, string?>? notes = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        ArgumentException.ThrowIfNullOrWhiteSpace(receipt);

        if (amount <= 0 || amount * 100 != decimal.Truncate(amount * 100))
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                "Amount must be positive and representable in the currency's smallest unit.");
        }

        if (receipt.Length > 40)
        {
            throw new ArgumentException("Receipt cannot exceed 40 characters.", nameof(receipt));
        }

        var keyId = _configuration["Razorpay:KeyId"];
        var keySecret = _configuration["Razorpay:KeySecret"];
        if (string.IsNullOrWhiteSpace(keyId) || string.IsNullOrWhiteSpace(keySecret))
        {
            throw new InvalidOperationException("Razorpay credentials are not configured.");
        }

        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{keyId}:{keySecret}"));
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            _configuration["Razorpay:BaseUrl"] + "orders")
        {
            Content = JsonContent.Create(new RazorPaymentOrderRequest(
                decimal.ToInt64(amount * 100),
                currency.Trim().ToUpperInvariant(),
                receipt,
                notes))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        using var response = await HttpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            RazorPaymentOrderErrorResponse? errorResponse = null;
            try
            {
                errorResponse = JsonSerializer.Deserialize<RazorPaymentOrderErrorResponse>(responseBody);
            }
            catch (JsonException)
            {
            }

            var message = errorResponse?.Error?.Description;
            throw new HttpRequestException(
                string.IsNullOrWhiteSpace(message)
                    ? $"Razorpay order creation failed with status code {(int)response.StatusCode}."
                    : message,
                null,
                response.StatusCode);
        }

        var order = JsonSerializer.Deserialize<RazorPaymentOrderResponse>(responseBody);
        return order ?? throw new InvalidOperationException("Razorpay returned an empty order response.");
    }

    public async Task<bool> VerifyPaymentSignature(string orderId, string paymentId, string signature)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderId);
        ArgumentException.ThrowIfNullOrWhiteSpace(paymentId);

        if (string.IsNullOrWhiteSpace(signature) || signature.Length != 64)
        {
            return false;
        }

        var keySecret = _configuration["Razorpay:KeySecret"];
        if (string.IsNullOrWhiteSpace(keySecret))
        {
            throw new InvalidOperationException("Razorpay key secret is not configured.");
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

        var payload = Encoding.UTF8.GetBytes($"{orderId}|{paymentId}");
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(keySecret));
        var expectedSignature = hmac.ComputeHash(payload);

        if (!CryptographicOperations.FixedTimeEquals(expectedSignature, providedSignature))
        {
            return false;
        }

        var payment = await _paymentRepository.GetByProviderOrderIdAsync(orderId);
        if (payment is null)
        {
            return false;
        }

        payment.ProviderReference = paymentId;
        payment.ProviderSignature = signature;
        await _paymentRepository.UpdateAsync(payment);
        return true;
    }

    public async Task<RazorPaymentRefundResponse> RefundPaymentAsync(
        string paymentId,
        long amount,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(paymentId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        var keyId = _configuration["Razorpay:KeyId"];
        var keySecret = _configuration["Razorpay:KeySecret"];
        var baseUrl = _configuration["Razorpay:BaseUrl"];
        if (string.IsNullOrWhiteSpace(keyId) || string.IsNullOrWhiteSpace(keySecret))
        {
            throw new InvalidOperationException("Razorpay credentials are not configured.");
        }

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Razorpay base URL is not configured.");
        }

        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{keyId}:{keySecret}"));
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{baseUrl.TrimEnd('/')}/payments/{Uri.EscapeDataString(paymentId)}/refund")
        {
            Content = JsonContent.Create(new { amount })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        using var response = await HttpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            RazorPaymentOrderErrorResponse? errorResponse = null;
            try
            {
                errorResponse = JsonSerializer.Deserialize<RazorPaymentOrderErrorResponse>(responseBody);
            }
            catch (JsonException)
            {
            }

            var message = errorResponse?.Error?.Description;
            throw new HttpRequestException(
                string.IsNullOrWhiteSpace(message)
                    ? $"Razorpay refund failed with status code {(int)response.StatusCode}."
                    : message,
                null,
                response.StatusCode);
        }

        var refund = JsonSerializer.Deserialize<RazorPaymentRefundResponse>(responseBody);
        return refund ?? throw new InvalidOperationException("Razorpay returned an empty refund response.");
    }

    public async Task<PaymentRefundOperationResult> RefundPaymentAsync(
        Guid paymentId,
        Guid? changedByUserId,
        CancellationToken cancellationToken = default)
    {
        var payment = await _paymentRepository.GetByIdAsync(paymentId);
        if (payment is null)
        {
            return Result(PaymentRefundOutcome.PaymentNotFound, "Payment not found.");
        }

        if (payment.PaymentMethod != PaymentMethod.Prepaid ||
            payment.Status != PaymentStatus.Paid ||
            !string.Equals(payment.Provider, "Razorpay", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(payment.ProviderReference))
        {
            return Result(PaymentRefundOutcome.Conflict, "Only paid Razorpay prepaid payments can be refunded.");
        }

        var refundEligibleReturnRequests = await _returnRequestRepository.GetByOrderIdWithDetailsAsync(
            payment.OrderId,
            cancellationToken);
        var refundReturnRequest = refundEligibleReturnRequests.FirstOrDefault(request =>
            request.Status is ReturnRequestStatus.PartiallyApproved or
                ReturnRequestStatus.Approved or
                ReturnRequestStatus.PickupScheduled or
                ReturnRequestStatus.Received);
        if (refundReturnRequest is null)
        {
            return Result(PaymentRefundOutcome.Conflict, "No approved return request is available to refund.");
        }

        var refundAmountInPaise = refundReturnRequest.TotalRefundAmount * 100m;
        if (refundAmountInPaise <= 0 ||
            refundAmountInPaise != decimal.Truncate(refundAmountInPaise) ||
            refundAmountInPaise > long.MaxValue)
        {
            return Result(
                PaymentRefundOutcome.InvalidRequest,
                "The return request refund amount must be positive and representable in paise.");
        }

        var amount = decimal.ToInt64(refundAmountInPaise);

        var maximumRefundAmount = payment.Amount * 100m;
        if (maximumRefundAmount != decimal.Truncate(maximumRefundAmount) || maximumRefundAmount > long.MaxValue)
        {
            return Result(PaymentRefundOutcome.Conflict, "Payment amount cannot be represented in paise.");
        }

        if (amount > maximumRefundAmount)
        {
            return Result(PaymentRefundOutcome.InvalidRequest, "Refund amount cannot exceed the payment amount.");
        }

        var paymentRefund = new PaymentRefund
        {
            Id = Guid.NewGuid(),
            PaymentId = payment.Id,
            Amount = amount,
            Currency = payment.Currency,
            Status = PaymentRefundStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        if (!await _paymentRefundRepository.TryAddPendingAsync(
                paymentRefund,
                decimal.ToInt64(maximumRefundAmount),
                cancellationToken))
        {
            return Result(PaymentRefundOutcome.Conflict, "Total refunds cannot exceed the payment amount.");
        }

        RazorPaymentRefundResponse refund;
        try
        {
            refund = await RefundPaymentAsync(payment.ProviderReference, amount, cancellationToken);
        }
        catch (HttpRequestException exception) when (exception.StatusCode is not null)
        {
            paymentRefund.Status = PaymentRefundStatus.Failed;
            paymentRefund.FailureReason = Truncate(exception.Message, 1000);
            paymentRefund.UpdatedAt = DateTime.UtcNow;
            await _paymentRefundRepository.UpdateAsync(paymentRefund, cancellationToken);

            return Result(PaymentRefundOutcome.ProviderFailure, exception.Message);
        }

        if (string.IsNullOrWhiteSpace(refund.Id))
        {
            throw new InvalidOperationException("Razorpay refund response did not include a refund ID.");
        }

        paymentRefund.ProviderRefundId = refund.Id;
        paymentRefund.Amount = refund.Amount;
        paymentRefund.BaseAmount = refund.BaseAmount;
        paymentRefund.Currency = refund.Currency ?? payment.Currency;
        paymentRefund.Receipt = refund.Receipt;
        paymentRefund.AcquirerArn = refund.AcquirerData?.Arn;
        paymentRefund.ProviderCreatedAt = refund.CreatedAt is null
            ? null
            : DateTimeOffset.FromUnixTimeSeconds(refund.CreatedAt.Value);
        paymentRefund.BatchId = refund.BatchId;
        paymentRefund.Status = refund.Status?.ToLowerInvariant() switch
        {
            "processed" => PaymentRefundStatus.Processed,
            "failed" => PaymentRefundStatus.Failed,
            _ => PaymentRefundStatus.Pending
        };
        paymentRefund.SpeedProcessed = refund.SpeedProcessed;
        paymentRefund.SpeedRequested = refund.SpeedRequested;
        paymentRefund.Notes = refund.Notes is { } notes && notes.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)
            ? notes.GetRawText()
            : null;
        paymentRefund.UpdatedAt = DateTime.UtcNow;
        await _paymentRefundRepository.UpdateAsync(paymentRefund, cancellationToken);

        if (paymentRefund.Status == PaymentRefundStatus.Processed)
        {
            var order = await _orderRepository.GetByIdWithDetailsAsync(payment.OrderId);
            if (order is null)
            {
                throw new InvalidOperationException("The refunded payment's order could not be found.");
            }

            if (order.Status != OrderStatus.Returned)
            {
                var updatedAt = DateTime.UtcNow;
                var previousStatus = order.Status;
                order.Status = OrderStatus.Returned;
                order.UpdatedAt = updatedAt;
                order.StatusHistory.Add(new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    PreviousStatus = previousStatus.ToString(),
                    NewStatus = OrderStatus.Returned.ToString(),
                    Note = $"Order marked returned after refund {refund.Id} was processed.",
                    CreatedAt = updatedAt
                });
                await _orderRepository.UpdateAsync(order);
            }

            if (refundReturnRequest.Status is ReturnRequestStatus.PartiallyApproved or
                ReturnRequestStatus.Approved or
                ReturnRequestStatus.PickupScheduled or
                ReturnRequestStatus.Received)
            {
                var previousReturnStatus = refundReturnRequest.Status;
                refundReturnRequest.Status = ReturnRequestStatus.Refunded;
                refundReturnRequest.StatusHistories.Add(new ReturnStatusHistory
                {
                    Id = Guid.NewGuid(),
                    ReturnRequestId = refundReturnRequest.Id,
                    PreviousStatus = previousReturnStatus.ToString(),
                    NewStatus = refundReturnRequest.Status.ToString(),
                    Note = $"Return request marked refunded after refund {refund.Id} was processed.",
                    ChangedByUserId = changedByUserId
                });
                await _returnRequestRepository.UpdateAsync(refundReturnRequest, cancellationToken);
            }
        }

        return new PaymentRefundOperationResult
        {
            Outcome = PaymentRefundOutcome.Succeeded,
            Refund = refund
        };
    }

    private static PaymentRefundOperationResult Result(PaymentRefundOutcome outcome, string message) => new()
    {
        Outcome = outcome,
        Message = message
    };

    private static string Truncate(string value, int maxLength) =>
        value.Length > maxLength ? value[..maxLength] : value;
}
