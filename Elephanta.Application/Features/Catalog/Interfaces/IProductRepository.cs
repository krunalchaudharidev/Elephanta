using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Elephanta.Application.Common;
using Elephanta.Domain.Entities;
using Elephanta.Application.Features.Catalog.DTOs;

namespace Elephanta.Application.Features.Catalog.Interfaces;

public interface IProductRepository
{
    // Category
    Task<Category> AddCategoryAsync(Category category);
    Task UpdateCategoryAsync(Category category);
    Task<Category?> GetCategoryByIdAsync(Guid id);
    Task<PagedResult<Category>> GetCategoriesAsync(int pageNumber, int pageSize, string? name, string? sort, bool? isActive);
    Task<Dictionary<Guid, int>> GetProductCountsByCategoryAsync(IEnumerable<Guid> categoryIds);

    // Product
    Task<Product> AddProductAsync(Product product);
    Task UpdateProductAsync(Product product);
    Task<bool> ApplyProductSaleAsync(
        Guid productId,
        int quantity,
        bool isCod,
        CancellationToken cancellationToken = default);
    Task<bool> ReserveProductQuantityAsync(
        Guid productId,
        int quantity,
        CancellationToken cancellationToken = default);
    Task ReleaseReservedProductQuantityAsync(
        Guid productId,
        int quantity,
        CancellationToken cancellationToken = default);
    Task RestoreProductSaleAsync(
        Guid productId,
        int quantity,
        CancellationToken cancellationToken = default);
    Task<Product?> GetProductByIdAsync(Guid id);
    Task<PagedResult<Product>> GetProductsAsync(int pageNumber, int pageSize);
    Task<List<ProductRecommendationResponse>> GetYouMayAlsoLikeAsync(Guid productId, Guid categoryId, decimal price, int count);

    // Category relationships / deletion helpers
    Task<bool> CategoryHasChildrenAsync(Guid categoryId);
    Task<bool> IsCategoryLinkedToProductsAsync(Guid categoryId);
    Task DeleteCategoryAsync(Guid categoryId);

    Task<Category?> GetCategoryByMediaIdAsync(Guid mediaId);

    // Images
    Task<ProductImage> AddImageAsync(ProductImage img);
    Task UpdateImageAsync(ProductImage img);
    Task<ProductImage?> GetImageByIdAsync(Guid id);
    Task<List<ProductImage>> GetImagesByProductAsync(Guid productId);
    Task DeleteImageAsync(Guid id);
    Task<ProductImage?> GetImageByMediaIdAsync(Guid mediaId);

    // Reviews
    Task<ProductReview> AddReviewAsync(ProductReview review);
    Task UpdateReviewAsync(ProductReview review, List<Guid>? imageIds);
    Task<ProductReview?> GetReviewByIdAsync(Guid id);
    Task<PagedResult<ProductReviewResponse>> GetReviewsByProductAsync(Guid productId, int pageNumber, int pageSize);

    // Search / filter
    Task<PagedResult<Product>> SearchProductsAsync(string? name, decimal? minPrice, decimal? maxPrice, List<Guid>? categoryIds, string? sort, bool? isActive, bool? isFeatured, int? minRating, bool? isStockAvailable, int pageNumber, int pageSize);
}
