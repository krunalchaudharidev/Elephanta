using Elephanta.Application.Common;
using Elephanta.Application.Features.Cart.Interfaces;
using Elephanta.Domain.Entities;
using CartEntity = Elephanta.Domain.Entities.Cart;

namespace Elephanta.Infrastructure.Services;

public class CartService : ICartService
{
    private readonly ICartRepository _repository;

    public CartService(ICartRepository repository)
    {
        _repository = repository;
    }

    public Task<CartEntity?> GetCartAsync(Guid? userId, string? sessionId)
        => _repository.GetCartAsync(userId, sessionId);

    public Task DeleteCartAsync(Guid cartId)
        => _repository.DeleteCartAsync(cartId);

    public Task<CartEntity> GetOrCreateCartAsync(Guid? userId, string? sessionId)
        => _repository.GetOrCreateCartAsync(userId, sessionId);

    public Task UpdateCartAsync(CartEntity cart)
        => _repository.UpdateCartAsync(cart);

    public Task<CartItem> AddItemToCartAsync(CartItem item)
        => _repository.AddItemToCartAsync(item);

    public Task<CartItem?> GetItemByProductIdAsync(Guid productId, Guid cartId)
        => _repository.GetItemByProductIdAsync(productId, cartId);

    public Task<CartItem?> GetItemByIdAsync(Guid id, Guid cartId)
        => _repository.GetItemByIdAsync(id, cartId);

    public Task DeleteItemAsync(Guid id, Guid cartId)
        => _repository.DeleteItemAsync(id, cartId);

    public Task<List<CartItem>> GetItemsAsync(Guid cartId)
        => _repository.GetItemsAsync(cartId);

    public Task<PagedResult<CartItem>> GetItemsAsync(Guid cartId, int pageNumber, int pageSize)
        => _repository.GetItemsAsync(cartId, pageNumber, pageSize);

    public Task UpdateItemAsync(CartItem item) => _repository.UpdateItemAsync(item);

    public bool TryCalculateCouponDiscount(Offer? offer, decimal subtotal, DateTime now, out decimal discount, out string? error)
    {
        discount = 0m;
        error = null;

        if (offer == null || !offer.IsActive || offer.IsDeleted || offer.StartDate > now || offer.EndDate < now)
        {
            error = "The applied coupon is invalid, inactive, or expired.";
            return false;
        }

        if (offer.UsageLimit.HasValue && offer.UsageCount >= offer.UsageLimit.Value)
        {
            error = "The applied coupon has reached its usage limit.";
            return false;
        }

        if (offer.MinimumOrderAmount.HasValue && subtotal < offer.MinimumOrderAmount.Value)
        {
            error = $"The minimum order amount for this coupon is {offer.MinimumOrderAmount.Value:F2}.";
            return false;
        }

        var normalizedType = offer.DiscountType.Replace(" ", string.Empty).Trim().ToLowerInvariant();
        var calculatedDiscount = normalizedType switch
        {
            "percentage" or "percent" => subtotal * offer.DiscountValue / 100m,
            "fixed" or "fixedamount" or "amount" => offer.DiscountValue,
            _ => -1m
        };

        if (calculatedDiscount < 0m)
        {
            error = "The applied coupon has an unsupported discount type.";
            return false;
        }

        if (offer.MaximumDiscountAmount.HasValue)
            calculatedDiscount = Math.Min(calculatedDiscount, offer.MaximumDiscountAmount.Value);

        discount = Math.Clamp(calculatedDiscount, 0m, subtotal);
        return true;
    }
}
