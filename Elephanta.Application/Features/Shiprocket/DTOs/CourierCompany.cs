namespace Elephanta.Application.Features.Shiprocket.DTOs;

public sealed class CourierCompany
{
    public int CourierCompanyId { get; set; }
    public string CourierName { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public decimal FreightCharge { get; set; }
    public decimal CoverageCharges { get; set; }
    public decimal CodCharges { get; set; }
    public decimal RtoCharges { get; set; }
    public decimal ChargeWeight { get; set; }
    public decimal Rating { get; set; }
    public string EstimatedDeliveryDays { get; set; } = string.Empty;
}
