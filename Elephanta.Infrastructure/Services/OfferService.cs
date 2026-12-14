using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Elephanta.Application.Common;
using Elephanta.Application.Features.Offers.Interfaces;
using Elephanta.Domain.Entities;

namespace Elephanta.Infrastructure.Services;

public class OfferService : IOfferService
{
    private readonly IOfferRepository _repo;

    public OfferService(IOfferRepository repo)
    {
        _repo = repo;
    }

    public Task<Offer> AddOfferAsync(Offer offer) => _repo.AddOfferAsync(offer);
    public Task UpdateOfferAsync(Offer offer) => _repo.UpdateOfferAsync(offer);
    public Task<Offer?> GetOfferByIdAsync(Guid id) => _repo.GetOfferByIdAsync(id);
    public Task<Offer?> GetOfferByCodeAsync(string code) => _repo.GetOfferByCodeAsync(code);
    public Task AddOfferUsageAsync(OfferUsage usage) => _repo.AddOfferUsageAsync(usage);
    public Task ReleaseOfferUsageForOrderAsync(Guid orderId) => _repo.ReleaseOfferUsageForOrderAsync(orderId);

    public async Task<(bool IsValid, decimal Discount, string? Error)> TryCalculateCouponDiscountAsync(
        Offer? offer,
        decimal subtotal,
        DateTime now,
        Guid? userId = null,
        string? guestEmail = null,
        string? guestPhoneNumber = null)
    {
        if (offer == null || !offer.IsActive || offer.IsDeleted || offer.StartDate > now || offer.EndDate < now)
        {
            return (false, 0m, "The applied coupon is invalid, inactive, or expired.");
        }

        if (offer.UsageLimit.HasValue && offer.UsageCount >= offer.UsageLimit.Value)
        {
            return (false, 0m, "The applied coupon has reached its usage limit.");
        }

        if (offer.UsageLimitPerCustomer is > 0)
        {
            if (userId.HasValue ||
                (!string.IsNullOrWhiteSpace(guestEmail) && !string.IsNullOrWhiteSpace(guestPhoneNumber)))
            {
                var usageCount = await _repo.GetCustomerUsageCountAsync(
                    offer.Id,
                    userId,
                    guestEmail,
                    guestPhoneNumber);
                if (usageCount >= offer.UsageLimitPerCustomer.Value)
                {
                    return (false, 0m, "You have reached the usage limit for this coupon.");
                }
            }
        }

        if (offer.MinimumOrderAmount.HasValue && subtotal < offer.MinimumOrderAmount.Value)
        {
            return (false, 0m, $"The minimum order amount for this coupon is {offer.MinimumOrderAmount.Value:F2}.");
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
            return (false, 0m, "The applied coupon has an unsupported discount type.");
        }

        if (offer.MaximumDiscountAmount.HasValue)
            calculatedDiscount = Math.Min(calculatedDiscount, offer.MaximumDiscountAmount.Value);

        return (true, Math.Clamp(calculatedDiscount, 0m, subtotal), null);
    }

    public Task<PagedResult<Offer>> GetOffersAsync(int pageNumber, int pageSize) => _repo.GetOffersAsync(pageNumber, pageSize);
    public Task<PagedResult<Offer>> SearchOffersAsync(string? name, string? code, string? sort, bool? isActive, int pageNumber, int pageSize, bool includeExpired = false)
        => _repo.SearchOffersAsync(name, code, sort, isActive, pageNumber, pageSize, includeExpired);

    public Task<OfferImage> AddImageAsync(OfferImage img) => _repo.AddImageAsync(img);
    public Task UpdateImageAsync(OfferImage img) => _repo.UpdateImageAsync(img);
    public Task<OfferImage?> GetImageByIdAsync(Guid id) => _repo.GetImageByIdAsync(id);
    public Task<List<OfferImage>> GetImagesByOfferAsync(Guid offerId) => _repo.GetImagesByOfferAsync(offerId);
    public Task DeleteImageAsync(Guid id) => _repo.DeleteImageAsync(id);
    public Task<OfferImage?> GetImageByMediaIdAsync(Guid mediaId) => _repo.GetImageByMediaIdAsync(mediaId);
}
