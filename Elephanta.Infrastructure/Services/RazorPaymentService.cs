using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Elephanta.Application.Features.Payments.DTOs;
using Elephanta.Application.Features.Payments.Interfaces;
using Microsoft.Extensions.Configuration;

namespace Elephanta.Infrastructure.Services;

public sealed class RazorPaymentService : IRazorPaymentService
{
    private static readonly HttpClient HttpClient = new();
    private readonly IConfiguration _configuration;
    private readonly IPaymentRepository _paymentRepository;

    public RazorPaymentService(IConfiguration configuration, IPaymentRepository paymentRepository)
    {
        _configuration = configuration;
        _paymentRepository = paymentRepository;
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
}
