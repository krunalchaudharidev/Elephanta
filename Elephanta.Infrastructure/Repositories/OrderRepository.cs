using Microsoft.EntityFrameworkCore;
using Elephanta.Application.Features.Orders.Interfaces;
using Elephanta.Domain.Entities;
using Elephanta.Infrastructure.Persistence;

namespace Elephanta.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly ElephantaDbContext _db;

    public OrderRepository(ElephantaDbContext db)
    {
        _db = db;
    }

    public async Task<Order> AddAsync(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (order.Id == Guid.Empty)
        {
            order.Id = Guid.NewGuid();
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        return order;
    }

    public async Task UpdateAsync(Order order)
    {
        _db.Orders.Update(order);
        await _db.SaveChangesAsync();
    }

    public Task<Order?> GetByIdWithDetailsAsync(Guid id)
    {
        return _db.Orders
            .Include(order => order.Items)
            .Include(order => order.Addresses)
            .Include(order => order.Payments)
            .Include(order => order.User)
            .Include(order => order.OrderShipments)
            .Include(order => order.StatusHistory)
            .FirstOrDefaultAsync(order => order.Id == id);
    }
}
