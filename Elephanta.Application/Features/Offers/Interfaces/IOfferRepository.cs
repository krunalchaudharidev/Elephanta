using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Elephanta.Application.Common;
using Elephanta.Domain.Entities;

namespace Elephanta.Application.Features.Offers.Interfaces;

public interface IOfferRepository
{
    Task<Offer> AddOfferAsync(Offer offer);
    Task UpdateOfferAsync(Offer offer);
    Task<Offer?> GetOfferByIdAsync(Guid id);
    Task<Offer?> GetOfferByCodeAsync(string code);
    Task<int> GetCustomerUsageCountAsync(
        Guid offerId,
        Guid? userId,
        string? guestEmail,
        string? guestPhoneNumber);
    Task AddOfferUsageAsync(OfferUsage usage);
    Task ReleaseOfferUsageForOrderAsync(Guid orderId);
    Task<PagedResult<Offer>> GetOffersAsync(int pageNumber, int pageSize);
    Task<PagedResult<Offer>> SearchOffersAsync(string? name, string? code, string? sort, bool? isActive, int pageNumber, int pageSize, bool includeExpired = false);

    Task<OfferImage> AddImageAsync(OfferImage img);
    Task UpdateImageAsync(OfferImage img);
    Task<OfferImage?> GetImageByIdAsync(Guid id);
    Task<List<OfferImage>> GetImagesByOfferAsync(Guid offerId);
    Task DeleteImageAsync(Guid id);
    Task<OfferImage?> GetImageByMediaIdAsync(Guid mediaId);
}
