using Elephanta.Application.Features.Orders.Interfaces;
using Elephanta.Application.Features.Shipments.Interfaces;
using Elephanta.Application.Features.Shiprocket.DTOs;
using Elephanta.Application.Features.Shiprocket.Interfaces;
using Elephanta.Domain.Entities;
using Elephanta.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Elephanta.Infrastructure.Services;

public class ShiprocketService : IShiprocketService
{
    private static readonly HttpClient HttpClient = new();
    private static readonly JsonSerializerOptions ShiprocketJsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
    private readonly IConfiguration _configuration;
    private readonly IShiprocketAuthService _authService;
    private readonly IOrderShipmentRepository _orderShipmentRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IReturnRequestRepository _returnRequestRepository;
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public ShiprocketService(
        IConfiguration configuration,
        IShiprocketAuthService authService,
        IOrderShipmentRepository orderShipmentRepository,
        IOrderRepository orderRepository,
        IReturnRequestRepository returnRequestRepository,
        IServiceScopeFactory serviceScopeFactory)
    {
        _configuration = configuration;
        _authService = authService;
        _orderShipmentRepository = orderShipmentRepository;
        _orderRepository = orderRepository;
        _returnRequestRepository = returnRequestRepository;
        _serviceScopeFactory = serviceScopeFactory;
    }

    public Task<string> GenerateTokenAsync(CancellationToken cancellationToken = default) =>
        _authService.GenerateTokenAsync(cancellationToken);

    public async Task LogoutTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/auth/logout");
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(string.Empty, Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        _authService.InvalidateToken(token);
    }

    public async Task<CourierCompany?> CheckCourierServiceabilityAsync(
        string token,
        CourierServiceabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(request);

        if (request.PickupPostcode is null || request.PickupPostcode <= 0 ||
            request.DeliveryPostcode is null || request.DeliveryPostcode <= 0)
        {
            throw new ArgumentException(
                "Valid pickup and delivery postcodes are required.",
                nameof(request));
        }

        if (request.OrderId is null &&
            (request.Cod is null ||
             string.IsNullOrWhiteSpace(request.Weight)))
        {
            throw new ArgumentException(
                "COD and weight are required when an order ID is not provided.",
                nameof(request));
        }

        if (request.QcCheck == 1 && request.IsReturn != 1)
        {
            throw new ArgumentException("QC check requires is_return to be 1.", nameof(request));
        }

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var queryParameters = new Dictionary<string, string?>
        {
            ["pickup_postcode"] = request.PickupPostcode.Value.ToString(CultureInfo.InvariantCulture),
            ["delivery_postcode"] = request.DeliveryPostcode?.ToString(CultureInfo.InvariantCulture),
            ["order_id"] = request.OrderId?.ToString(CultureInfo.InvariantCulture),
            ["cod"] = request.Cod is null ? null : request.Cod.Value ? "1" : "0",
            ["weight"] = request.Weight,
            ["length"] = request.Length?.ToString(CultureInfo.InvariantCulture),
            ["breadth"] = request.Breadth?.ToString(CultureInfo.InvariantCulture),
            ["height"] = request.Height?.ToString(CultureInfo.InvariantCulture),
            ["declared_value"] = request.DeclaredValue?.ToString(CultureInfo.InvariantCulture),
            ["mode"] = request.Mode,
            ["is_return"] = request.IsReturn?.ToString(CultureInfo.InvariantCulture),
            ["couriers_type"] = request.CouriersType?.ToString(CultureInfo.InvariantCulture),
            ["only_local"] = request.OnlyLocal?.ToString(CultureInfo.InvariantCulture),
            ["qc_check"] = request.QcCheck?.ToString(CultureInfo.InvariantCulture)
        };
        var queryString = string.Join("&", queryParameters
            .Where(parameter => parameter.Value is not null)
            .Select(parameter => $"{Uri.EscapeDataString(parameter.Key)}={Uri.EscapeDataString(parameter.Value!)}"));
        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/courier/serviceability?{queryString}");

        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JsonElement>(
            cancellationToken: cancellationToken);

        return SelectPreferredCourierCompany(result);
    }

    private static CourierCompany? SelectPreferredCourierCompany(JsonElement result)
    {
        if (result.ValueKind != JsonValueKind.Object ||
            !result.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Object ||
            !data.TryGetProperty("available_courier_companies", out var availableCompanies) ||
            availableCompanies.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        return availableCompanies.EnumerateArray()
            .Where(company => company.ValueKind == JsonValueKind.Object && ReadInt32(company, "blocked") == 0)
            .Select(company => new CourierCompany
            {
                CourierCompanyId = ReadInt32(company, "courier_company_id"),
                CourierName = ReadString(company, "courier_name"),
                Rate = ReadDecimal(company, "rate"),
                FreightCharge = ReadDecimal(company, "freight_charge"),
                CoverageCharges = ReadDecimal(company, "coverage_charges"),
                CodCharges = ReadDecimal(company, "cod_charges"),
                RtoCharges = ReadDecimal(company, "rto_charges"),
                ChargeWeight = ReadDecimal(company, "charge_weight"),
                Rating = ReadDecimal(company, "rating"),
                EstimatedDeliveryDays = ReadString(company, "estimated_delivery_days")
            })
            .Where(company => company.Rate > 0 && company.FreightCharge > 0)
            .OrderBy(company => company.Rate)
            .ThenBy(company => ParseEstimatedDeliveryDays(company.EstimatedDeliveryDays) ?? decimal.MaxValue)
            .ThenByDescending(company => company.Rating)
            .FirstOrDefault();
    }

    private static decimal? ParseEstimatedDeliveryDays(string estimatedDeliveryDays)
    {
        return decimal.TryParse(
            estimatedDeliveryDays,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out var days)
            ? days
            : null;
    }

    private static int ReadInt32(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return 0;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
        {
            return number;
        }

        return value.ValueKind == JsonValueKind.String &&
               int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number)
            ? number
            : 0;
    }

    private static decimal ReadDecimal(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return 0;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number))
        {
            return number;
        }

        return value.ValueKind == JsonValueKind.String &&
               decimal.TryParse(value.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out number)
            ? number
            : 0;
    }

    private static string ReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value) || value.ValueKind == JsonValueKind.Null)
        {
            return string.Empty;
        }

        return value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : value.ToString();
    }

    public async Task<CreateCustomOrderResponse> CreateCustomOrderAsync(
        Guid? userId,
        string token,
        CreateCustomOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureLiveProductionOperation();
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.OrderId, nameof(request.OrderId));
        ValidateCustomOrderRequest(request);

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/orders/create/adhoc");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(request, options: ShiprocketJsonOptions)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<CreateCustomOrderResponse>(
            cancellationToken: cancellationToken);

        var createOrderResponse = result ?? throw new InvalidOperationException("Shiprocket returned an empty order response.");
        var orderShipment = await _orderShipmentRepository.GetByOrderNumberAsync(request.OrderId);
        if (orderShipment is null)
        {
            throw new InvalidOperationException($"No OrderShipment was found for order '{request.OrderId}'.");
        }

        orderShipment.ShiprocketOrderId = createOrderResponse.OrderId;
        orderShipment.ShipmentId = createOrderResponse.ShipmentId;
        orderShipment.ShipmentStatus = ShiprocketShipmentStatus.PickupQueued;
        orderShipment.Note = "Shipment has been created successfully in Shiprocket.";
        orderShipment.UpdatedAt = DateTime.UtcNow;
        await _orderShipmentRepository.UpdateAsync(orderShipment);

        var order = await _orderRepository.GetByIdWithDetailsAsync(orderShipment.OrderId);
        if (order is not null)
        {
            var previousStatus = order.Status;
            order.Status = OrderStatus.Processing;
            order.StatusHistory.Add(new OrderStatusHistory
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                PreviousStatus = previousStatus.ToString(),
                NewStatus = order.Status.ToString(),
                Note = "Order is being prepared for shipment.",
                ChangedByUserId = userId,
                CreatedAt = DateTime.UtcNow
            });

            await _orderRepository.UpdateAsync(order);
        }

        return createOrderResponse;
    }

    public async Task<CreateReturnOrderResponse> CreateReturnOrderAsync(
        string token,
        CreateReturnOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureReturnOrderOperationEnabled();
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.OrderId, nameof(request.OrderId));

        if (request.PickupPincode <= 0 || request.ShippingPincode <= 0 ||
            request.OrderItems is null || request.OrderItems.Count == 0 || request.Length <= 0 || request.Breadth <= 0 ||
            request.Height <= 0 || request.Weight <= 0)
        {
            throw new ArgumentException("Valid address, item, and package details are required.", nameof(request));
        }

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/orders/create/return");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(request, options: ShiprocketJsonOptions)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<CreateReturnOrderResponse>(
            cancellationToken: cancellationToken);
        var createReturnOrderResponse = result
            ?? throw new InvalidOperationException("Shiprocket returned an empty return-order response.");

        if (createReturnOrderResponse.OrderId is null || createReturnOrderResponse.ShipmentId is null)
        {
            throw new InvalidOperationException("Shiprocket return-order response did not include order and shipment IDs.");
        }

        return createReturnOrderResponse;
    }

    // UpdateCustomOrderAsync method not in use
    public async Task<UpdateCustomOrderResponse> UpdateCustomOrderAsync(
        string token,
        CreateCustomOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureLiveProductionOperation();
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.OrderId, nameof(request.OrderId));

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/orders/update/adhoc");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(request, options: ShiprocketJsonOptions)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<UpdateCustomOrderResponse>(
            cancellationToken: cancellationToken);

        return result ?? throw new InvalidOperationException("Shiprocket returned an empty order update response.");
    }

    public async Task<GenerateAwbResponse> GenerateAwbForShipmentAsync(
        string token,
        GenerateAwbRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureLiveProductionOperation();
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(request);
        Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

        if (!string.IsNullOrWhiteSpace(request.Status) &&
            !string.Equals(request.Status, "reassign", StringComparison.Ordinal))
        {
            throw new ArgumentException("Status must be 'reassign' when specified.", nameof(request));
        }

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/courier/assign/awb");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(request, options: ShiprocketJsonOptions)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GenerateAwbResponse>(
            cancellationToken: cancellationToken);

        var generateAwbResponse = result ?? throw new InvalidOperationException("Shiprocket returned an empty AWB assignment response.");
        var awbData = generateAwbResponse.Response?.Data;
        if (awbData is null)
        {
            throw new InvalidOperationException("Shiprocket returned an AWB response without shipment data.");
        }

        var orderShipment = await _orderShipmentRepository.GetByShipmentIdAsync(request.ShipmentId!.Value);
        if (orderShipment is not null)
        {
            orderShipment.AwbCode = awbData.AwbCode;
            orderShipment.CourierCompanyId = awbData.CourierCompanyId;
            orderShipment.CourierName = awbData.CourierName;
            orderShipment.ShipmentStatus = ShiprocketShipmentStatus.AwbAssigned;
            orderShipment.UpdatedAt = DateTime.UtcNow;
            orderShipment.Note = "Airway Bill number has been generated successfully.";
            await _orderShipmentRepository.UpdateAsync(orderShipment);
        }
        else
        {
            var returnShipment = await _returnRequestRepository.GetReturnShipmentByShipmentIdAsync(
                request.ShipmentId.Value,
                cancellationToken);
            if (returnShipment is null)
            {
                throw new InvalidOperationException($"No order or return shipment was found for shipment '{request.ShipmentId}'.");
            }

            returnShipment.AwbCode = awbData.AwbCode;
            returnShipment.CourierCompanyId = awbData.CourierCompanyId;
            returnShipment.CourierName = awbData.CourierName;
            returnShipment.ShipmentStatus = ShiprocketShipmentStatus.AwbAssigned;
            returnShipment.UpdatedAt = DateTime.UtcNow;
            returnShipment.Note = "Airway Bill number has been generated successfully.";
            await _returnRequestRepository.UpdateReturnShipmentAsync(returnShipment, cancellationToken);
        }

        return generateAwbResponse;
    }

    public async Task<RequestShipmentPickupResponse> RequestShipmentPickupAsync(
        Guid? userId,
        string token,
        RequestShipmentPickupRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureLiveProductionOperation();
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(request);
        Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

        if (!string.IsNullOrWhiteSpace(request.Status) &&
            !string.Equals(request.Status, "retry", StringComparison.Ordinal))
        {
            throw new ArgumentException("Status must be 'retry' when specified.", nameof(request));
        }

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/courier/generate/pickup");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(request, options: ShiprocketJsonOptions)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<RequestShipmentPickupResponse>(
            cancellationToken: cancellationToken);

        var pickupResponse = result ?? throw new InvalidOperationException("Shiprocket returned an empty pickup response.");
        foreach (var shipmentId in request.ShipmentIds.Distinct())
        {
            var orderShipment = await _orderShipmentRepository.GetByShipmentIdAsync(shipmentId);
            if (orderShipment is null)
            {
                continue;
            }

            orderShipment.ShipmentStatus = ShiprocketShipmentStatus.PickupScheduled;
            orderShipment.Note = "Courier pickup request has been submitted.";
            orderShipment.IsPickupScheduled = true;
            orderShipment.PickupScheduledDate = DateTimeOffset.TryParse(
                pickupResponse.Response?.PickupScheduledDate,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out var pickupScheduledDate)
                ? pickupScheduledDate.ToUniversalTime()
                : null;
            orderShipment.UpdatedAt = DateTime.UtcNow;
            await _orderShipmentRepository.UpdateAsync(orderShipment);

            var order = await _orderRepository.GetByIdWithDetailsAsync(orderShipment.OrderId);
            if (order is not null && order.Status != OrderStatus.ReadyToShip)
            {
                var previousStatus = order.Status;
                order.Status = OrderStatus.ReadyToShip;
                order.StatusHistory.Add(new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    PreviousStatus = previousStatus.ToString(),
                    NewStatus = order.Status.ToString(),
                    Note = "Order has been packed and is ready for courier pickup.",
                    ChangedByUserId = userId,
                    CreatedAt = DateTime.UtcNow
                });
                await _orderRepository.UpdateAsync(order);
            }
        }

        return pickupResponse;
    }

    public async Task<GenerateLabelResponse> GenerateLabelAsync(
        string token,
        GenerateLabelRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureLiveProductionOperation();
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(request);
        Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

        if (request.ShipmentIds.Any(shipmentId => shipmentId <= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Shipment IDs must be positive.");
        }

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/courier/generate/label");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(request, options: ShiprocketJsonOptions)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GenerateLabelResponse>(
            cancellationToken: cancellationToken);

        var labelResponse = result ?? throw new InvalidOperationException("Shiprocket returned an empty label response.");
        if (!string.IsNullOrWhiteSpace(labelResponse.LabelUrl))
        {
            foreach (var shipmentId in request.ShipmentIds.Distinct())
            {
                var orderShipment = await _orderShipmentRepository.GetByShipmentIdAsync(shipmentId);
                if (orderShipment is null)
                {
                    continue;
                }

                orderShipment.LabelUrl = await DownloadAndSaveShiprocketPdfAsync(
                    labelResponse.LabelUrl,
                    "labels",
                    $"LABEL-{shipmentId}.pdf",
                    cancellationToken);
                orderShipment.UpdatedAt = DateTime.UtcNow;
                await _orderShipmentRepository.UpdateAsync(orderShipment);
            }
        }

        return labelResponse;
    }

    public async Task<GenerateManifestResponse> GenerateManifestAsync(
        string token,
        GenerateLabelRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureLiveProductionOperation();
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(request);
        Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

        if (request.ShipmentIds.Any(shipmentId => shipmentId <= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Shipment IDs must be positive.");
        }

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/manifests/generate");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(request, options: ShiprocketJsonOptions)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GenerateManifestResponse>(
            cancellationToken: cancellationToken);

        var manifestResponse = result ?? throw new InvalidOperationException("Shiprocket returned an empty manifest response.");
        if (!string.IsNullOrWhiteSpace(manifestResponse.ManifestUrl))
        {
            foreach (var shipmentId in request.ShipmentIds.Distinct())
            {
                var orderShipment = await _orderShipmentRepository.GetByShipmentIdAsync(shipmentId);
                if (orderShipment is null)
                {
                    continue;
                }

                orderShipment.ManifestUrl = await DownloadAndSaveShiprocketPdfAsync(
                    manifestResponse.ManifestUrl,
                    "manifests",
                    $"MANIFEST-{shipmentId}.pdf",
                    cancellationToken);
                orderShipment.UpdatedAt = DateTime.UtcNow;
                await _orderShipmentRepository.UpdateAsync(orderShipment);
            }
        }

        return manifestResponse;
    }

    public async Task<GenerateInvoiceResponse> GenerateInvoiceAsync(
        string token,
        GenerateInvoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureLiveProductionOperation();
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(request);
        Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

        if (request.Ids.Any(id => id <= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Order IDs must be positive.");
        }

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/orders/print/invoice");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(request, options: ShiprocketJsonOptions)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GenerateInvoiceResponse>(
            cancellationToken: cancellationToken);

        var invoiceResponse = result ?? throw new InvalidOperationException("Shiprocket returned an empty invoice response.");
        if (!string.IsNullOrWhiteSpace(invoiceResponse.InvoiceUrl))
        {
            foreach (var shiprocketOrderId in request.Ids.Distinct())
            {
                var orderShipment = await _orderShipmentRepository.GetByShiprocketOrderIdAsync(shiprocketOrderId);
                if (orderShipment is null)
                {
                    continue;
                }

                orderShipment.InvoiceUrl = await DownloadAndSaveShiprocketPdfAsync(
                    invoiceResponse.InvoiceUrl,
                    "invoices",
                    $"INV-{shiprocketOrderId}.pdf",
                    cancellationToken);
                orderShipment.UpdatedAt = DateTime.UtcNow;
                await _orderShipmentRepository.UpdateAsync(orderShipment);
            }
        }

        return invoiceResponse;
    }

    private static async Task<string> DownloadAndSaveShiprocketPdfAsync(
        string shiprocketPdfUrl,
        string subFolder,
        string fileName,
        CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(shiprocketPdfUrl, UriKind.Absolute, out var pdfUri) || pdfUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("Shiprocket returned an invalid PDF URL.");
        }

        var contentRoot = AppContext.BaseDirectory;
        var folderPath = Path.Combine(contentRoot, "uploads", "shiprocket", subFolder);
        Directory.CreateDirectory(folderPath);

        var fullFilePath = Path.Combine(folderPath, fileName);
        var pdfBytes = await HttpClient.GetByteArrayAsync(pdfUri, cancellationToken);
        await File.WriteAllBytesAsync(fullFilePath, pdfBytes, cancellationToken);

        return $"/uploads/shiprocket/{subFolder}/{fileName}";
    }

    public async Task CancelOrdersAsync(
        Guid? userId,
        string token,
        CancelOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureLiveProductionOperation();
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(request);
        Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/orders/cancel");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(request, options: ShiprocketJsonOptions)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var scope = _serviceScopeFactory.CreateScope();
        var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();
        foreach (var shiprocketOrderId in request.Ids.Distinct())
        {
            var orderShipment = await _orderShipmentRepository.GetByShiprocketOrderIdAsync(shiprocketOrderId);
            if (orderShipment is null)
            {
                continue;
            }

            await orderService.CancelOrderLocallyAsync(orderShipment.OrderId, userId);
        }
    }

    public async Task<CancelShipmentResponse> CancelShipmentAsync(
        string token,
        CancelShipmentRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureLiveProductionOperation();
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(request);
        Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

        if (request.Awbs.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("AWB values must not be empty.", nameof(request));
        }

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/orders/cancel/shipment/awbs");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(request, options: ShiprocketJsonOptions)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<CancelShipmentResponse>(
            cancellationToken: cancellationToken);

        return result ?? throw new InvalidOperationException("Shiprocket returned an empty shipment cancellation response.");
    }

    public async Task<AwbTrackingResponse> GetTrackingThroughAwbAsync(
        string token,
        string awbCode,
        CancellationToken cancellationToken = default)
    {
        EnsureLiveProductionOperation();
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentException.ThrowIfNullOrWhiteSpace(awbCode);

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri(
            $"{baseUrl.TrimEnd('/')}/courier/track/awb/{Uri.EscapeDataString(awbCode)}");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<AwbTrackingResponse>(
            cancellationToken: cancellationToken);

        return result ?? throw new InvalidOperationException("Shiprocket returned an empty tracking response.");
    }

    public async Task<AwbTrackingResponse> GetTrackingThroughShipmentIdAsync(
        string token,
        long shipmentId,
        CancellationToken cancellationToken = default)
    {
        EnsureLiveProductionOperation();
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(shipmentId);

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Shiprocket base URL is not configured.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/courier/track/shipment/{shipmentId}");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<AwbTrackingResponse>(
            cancellationToken: cancellationToken);

        return result ?? throw new InvalidOperationException("Shiprocket returned an empty tracking response.");
    }

    private static void ValidateCustomOrderRequest(CreateCustomOrderRequest request)
    {
        Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

        foreach (var item in request.OrderItems)
        {
            ArgumentNullException.ThrowIfNull(item);
            Validator.ValidateObject(item, new ValidationContext(item), validateAllProperties: true);
        }

        if (request.ShippingIsBilling == false &&
            (string.IsNullOrWhiteSpace(request.ShippingCustomerName) ||
             string.IsNullOrWhiteSpace(request.ShippingAddress) ||
             string.IsNullOrWhiteSpace(request.ShippingCity) ||
             request.ShippingPincode is null ||
             string.IsNullOrWhiteSpace(request.ShippingCountry) ||
             string.IsNullOrWhiteSpace(request.ShippingState) ||
             request.ShippingPhone is null))
        {
            throw new ValidationException(
                "Shipping customer, address, city, pincode, country, state, and phone are required when shipping differs from billing.");
        }

        if (request.Length <= 0.5m || request.Breadth <= 0.5m || request.Height <= 0.5m)
        {
            throw new ValidationException("Shipment length, breadth, and height must be greater than 0.5 cm.");
        }

        if (request.Weight <= 0)
        {
            throw new ValidationException("Shipment weight must be greater than 0 kg.");
        }
    }

    private void EnsureLiveProductionOperation()
    {
        if (!bool.TryParse(_configuration["Shiprocket:IsProduction"], out var isProduction) || !isProduction)
        {
            throw new InvalidOperationException(
                "This Shiprocket operation is disabled. Set Shiprocket:IsProduction to true only for live production.");
        }
    }

    private void EnsureReturnOrderOperationEnabled()
    {
        if (bool.TryParse(_configuration["Shiprocket:IsProduction"], out var isProduction) && isProduction)
        {
            return;
        }

        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        if (Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) &&
            string.Equals(uri.Host, "api-sandbox.shiprocket.in", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        throw new InvalidOperationException(
            "Shiprocket return-order creation is disabled. Configure the sandbox URL or enable live production explicitly.");
    }
}
