using Elephanta.Domain.Entities;

namespace Elephanta.Application.Features.Orders.Interfaces;

public interface IOrderRepository
{
    Task<Order> AddAsync(Order order);

    Task UpdateAsync(Order order);

    Task<Order?> GetByIdWithDetailsAsync(Guid id);
}
