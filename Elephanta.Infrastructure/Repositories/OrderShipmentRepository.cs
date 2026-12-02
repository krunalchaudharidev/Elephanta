using Elephanta.Application.Features.Shipments.Interfaces;
using Elephanta.Domain.Entities;
using Elephanta.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Elephanta.Infrastructure.Repositories;

public class OrderShipmentRepository : IOrderShipmentRepository
{
    private readonly ElephantaDbContext _db;

    public OrderShipmentRepository(ElephantaDbContext db)
    {
        _db = db;
    }

    public async Task<OrderShipment> AddAsync(OrderShipment orderShipment)
    {
        if (orderShipment.Id == Guid.Empty)
        {
            orderShipment.Id = Guid.NewGuid();
        }

        _db.OrderShipments.Add(orderShipment);
        await _db.SaveChangesAsync();
        return orderShipment;
    }

    public async Task UpdateAsync(OrderShipment orderShipment)
    {
        _db.OrderShipments.Update(orderShipment);
        await _db.SaveChangesAsync();
    }

    public Task<OrderShipment?> GetByIdAsync(Guid id)
    {
        return _db.OrderShipments
            .FirstOrDefaultAsync(orderShipment => orderShipment.Id == id);
    }

    public Task<OrderShipment?> GetByOrderNumberAsync(string orderNumber)
    {
        return _db.OrderShipments
            .Include(orderShipment => orderShipment.Order)
            .FirstOrDefaultAsync(orderShipment => orderShipment.Order.OrderNumber == orderNumber);
    }

    public Task<OrderShipment?> GetByOrderIdAsync(Guid orderId)
    {
        return _db.OrderShipments
            .FirstOrDefaultAsync(orderShipment => orderShipment.OrderId == orderId);
    }
}
