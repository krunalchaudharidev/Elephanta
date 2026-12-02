using Elephanta.Application.Features.Shiprocket.DTOs;

namespace Elephanta.Application.Features.Shiprocket.Interfaces;

public interface IShiprocketService
{
    Task<string> GenerateTokenAsync(CancellationToken cancellationToken = default);

    Task LogoutTokenAsync(string token, CancellationToken cancellationToken = default);

    Task<CourierCompany?> CheckCourierServiceabilityAsync(
        string token,
        CourierServiceabilityRequest request,
        CancellationToken cancellationToken = default);

    Task<CreateCustomOrderResponse> CreateCustomOrderAsync(
        string token,
        CreateCustomOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<UpdateCustomOrderResponse> UpdateCustomOrderAsync(
        string token,
        CreateCustomOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<GenerateAwbResponse> GenerateAwbForShipmentAsync(
        string token,
        GenerateAwbRequest request,
        CancellationToken cancellationToken = default);

    Task<RequestShipmentPickupResponse> RequestShipmentPickupAsync(
        string token,
        RequestShipmentPickupRequest request,
        CancellationToken cancellationToken = default);

    Task<GenerateLabelResponse> GenerateLabelAsync(
        string token,
        GenerateLabelRequest request,
        CancellationToken cancellationToken = default);

    Task<GenerateManifestResponse> GenerateManifestAsync(
        string token,
        GenerateLabelRequest request,
        CancellationToken cancellationToken = default);

    Task<GenerateInvoiceResponse> GenerateInvoiceAsync(
        string token,
        GenerateInvoiceRequest request,
        CancellationToken cancellationToken = default);

    Task CancelOrdersAsync(
        string token,
        CancelOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<CancelShipmentResponse> CancelShipmentAsync(
        string token,
        CancelShipmentRequest request,
        CancellationToken cancellationToken = default);

    Task<AwbTrackingResponse> GetTrackingThroughAwbAsync(
        string token,
        string awbCode,
        CancellationToken cancellationToken = default);

    Task<AwbTrackingResponse> GetTrackingThroughShipmentIdAsync(
        string token,
        long shipmentId,
        CancellationToken cancellationToken = default);
}
