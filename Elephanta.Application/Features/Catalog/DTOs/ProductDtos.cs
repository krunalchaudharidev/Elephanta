using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Elephanta.Application.Features.Catalog.DTOs;

public class ProductRequest
{
    [Required]
    [StringLength(250)]
    public string Name { get; set; } = null!;

    [Required]
    [StringLength(250)]
    public string Slug { get; set; } = null!;

    [Required]
    [StringLength(100)]
    public string SKU { get; set; } = null!;

    public string? ShortDescription { get; set; }

    public string? Description { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Price { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? CompareAtPrice { get; set; }

    public decimal? PackageLength { get; set; }

    public decimal? PackageBreadth { get; set; }

    public decimal? PackageHeight { get; set; }

    public decimal? GrossWeight { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsFeatured { get; set; } = false;

    public bool UseCommonFaqs { get; set; } = false;

    [Required]
    public Guid CategoryId { get; set; }

    // Optional media ids to create ProductImage records for the new product
    public List<Guid> ImageIds { get; set; } = new List<Guid>();

    // Optional: media id to mark as primary for this product's images
    public Guid? PrimaryImageId { get; set; }
}

public class ProductUpdateRequest
{
    public string? Name { get; set; }

    public string? Slug { get; set; }

    public string? SKU { get; set; }

    public string? ShortDescription { get; set; }

    public string? Description { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? Price { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? CompareAtPrice { get; set; }

    public decimal? PackageLength { get; set; }

    public decimal? PackageBreadth { get; set; }

    public decimal? PackageHeight { get; set; }

    public decimal? GrossWeight { get; set; }

    [Range(0, int.MaxValue)]
    public int? StockQuantity { get; set; }

    public bool? IsActive { get; set; }

    public bool? IsFeatured { get; set; }

    public bool? UseCommonFaqs { get; set; }

    public Guid? CategoryId { get; set; }

    public List<Guid>? ImageIds { get; set; }

    // Optional: media id to mark as primary for this product's images
    public Guid? PrimaryImageId { get; set; }
}

public class ProductResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public string SKU { get; set; } = null!;

    public string? ShortDescription { get; set; }

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public decimal? CompareAtPrice { get; set; }

    public decimal? PackageLength { get; set; }

    public decimal? PackageBreadth { get; set; }

    public decimal? PackageHeight { get; set; }

    public decimal? GrossWeight { get; set; }

    public int StockQuantity { get; set; }

    public int ReservedQuantity { get; set; }

    public int SoldQuantity { get; set; }

    public bool IsActive { get; set; }

    public bool IsFeatured { get; set; }

    public bool UseCommonFaqs { get; set; }

    public Guid CategoryId { get; set; }

    public List<Guid> ImageIds { get; set; } = new List<Guid>();

    public int ReviewCount { get; set; }

    public decimal AverageRating { get; set; }

    // Optional: include the category name for convenience in responses
    public string? CategoryName { get; set; }

    // Optional: primary image media id for the product
    public Guid? PrimaryImageId { get; set; }

    public bool? IsCategoryActive { get; set; }
}

public class ProductRecommendationResponse : ProductResponse
{
    public List<ProductReviewResponse> Reviews { get; set; } = new();
}
