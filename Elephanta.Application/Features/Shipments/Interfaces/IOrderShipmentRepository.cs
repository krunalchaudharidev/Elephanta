using Elephanta.Domain.Entities;

namespace Elephanta.Application.Features.Shipments.Interfaces;

public interface IOrderShipmentRepository
{
    Task<OrderShipment> AddAsync(OrderShipment orderShipment);

    Task UpdateAsync(OrderShipment orderShipment);

    Task<OrderShipment?> GetByIdAsync(Guid id);

    Task<OrderShipment?> GetByOrderNumberAsync(string orderNumber);

    Task<OrderShipment?> GetByOrderIdAsync(Guid orderId);

    Task<OrderShipment?> GetByShipmentIdAsync(long shipmentId);

    Task<OrderShipment?> GetByShiprocketOrderIdAsync(long shiprocketOrderId);
}
