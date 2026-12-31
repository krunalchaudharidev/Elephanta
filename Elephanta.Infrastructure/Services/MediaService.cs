using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Elephanta.Application.Features.Media.Interfaces;
using Elephanta.Application.Features.Media.DTOs;
using Elephanta.Domain.Entities;
using ImageMagick;

namespace Elephanta.Infrastructure.Services;

public class MediaService : IMediaService
{
    private readonly IMediaRepository _repo;
    private readonly string _contentRoot;
    private readonly string[] _subFolders = new[] { "category", "offer", "product", "product-review", "user", "order-return" };

    public MediaService(IMediaRepository repo)
    {
        _repo = repo;
        _contentRoot = AppContext.BaseDirectory ?? Directory.GetCurrentDirectory();
    }

    public async Task<MediaDto> SaveAsync(ImageUploadDto dto)
    {
        const long compressionThresholdBytes = 200 * 1024;
        var uploadsRoot = Path.Combine(_contentRoot, "uploads");
        if (!Directory.Exists(uploadsRoot)) Directory.CreateDirectory(uploadsRoot);
        var folder = _subFolders.Contains(dto?.ModuleType?.ToLower()) ? dto.ModuleType.ToLower() : "product";
        var folderPath = Path.Combine(uploadsRoot, folder);
        if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);
        var ext = Path.GetExtension(dto.FileName) ?? string.Empty;
        var timestamp = DateTime.UtcNow.ToString("ddMMyyyyHHmmss");
        var safeModule = string.IsNullOrWhiteSpace(dto.ModuleType) ? "product" : dto.ModuleType.ToLowerInvariant();
        var fileName = $"{safeModule}_{timestamp}_{Guid.NewGuid()}{ext}";
        var relativePath = Path.Combine("uploads", folder, fileName);
        var fullPath = Path.Combine(_contentRoot, relativePath);

        if (dto.IsCompress)
        {
            if (dto.Content.CanSeek)
            {
                dto.Content.Position = 0;
            }

            await using var inMs = new MemoryStream();
            await dto.Content.CopyToAsync(inMs);
            if (inMs.Length <= compressionThresholdBytes)
            {
                await using var fs = File.Create(fullPath);
                inMs.Position = 0;
                await inMs.CopyToAsync(fs);
            }
            else
            {
                inMs.Position = 0;
                using var image = new MagickImage(inMs);
                var lower = dto.ContentType?.ToLowerInvariant() ?? string.Empty;
                image.Strip();

                var scale = Math.Min(1600d / image.Width, 1600d / image.Height);
                if (scale < 1)
                {
                    image.Resize(
                        (uint)Math.Round(image.Width * scale),
                        (uint)Math.Round(image.Height * scale));
                }

                image.Quality = 60;
                if (lower.Contains("png"))
                {
                    image.Quantize(new QuantizeSettings { Colors = 256 });
                    image.Format = MagickFormat.Png;
                    image.Settings.SetDefine(MagickFormat.Png, "compression-level", "9");
                    image.Settings.SetDefine(MagickFormat.Png, "compression-filter", "5");
                    image.Write(fullPath, MagickFormat.Png);
                }
                else if (lower.Contains("jpeg") || lower.Contains("jpg"))
                {
                    image.Format = MagickFormat.Jpeg;
                    image.Write(fullPath, MagickFormat.Jpeg);
                }
                else
                {
                    image.Write(fullPath);
                }
            }
        }
        else
        {
            using (var fs = File.Create(fullPath))
            {
                await dto.Content.CopyToAsync(fs);
            }
        }

        var fi = new FileInfo(fullPath);

        var media = new Media
        {
            Id = Guid.NewGuid(),
            FileName = fileName,
            FilePath = relativePath,
            FileType = dto.ContentType,
            FileSizeBytes = fi.Length,
            ModuleType = folder,
            CreatedAt = DateTime.UtcNow
        };

        await _repo.AddAsync(media);
        return new MediaDto
        {
            Id = media.Id,
            FileName = media.FileName,
            FilePath = media.FilePath,
            FileType = media.FileType,
            FileSizeBytes = media.FileSizeBytes,
            ModuleType = media.ModuleType,
            CreatedAt = media.CreatedAt
        };
    }

    public async Task<(MediaDto?, Stream?)> GetFileAsync(Guid id)
    {
        var media = await _repo.GetByIdAsync(id);
        if (media == null) return (null, null);

        var fullPath = Path.Combine(_contentRoot, media.FilePath);
        if (!File.Exists(fullPath)) return (new MediaDto
        {
            Id = media.Id,
            FileName = media.FileName,
            FilePath = media.FilePath,
            FileType = media.FileType,
            FileSizeBytes = media.FileSizeBytes,
            ModuleType = media.ModuleType,
            CreatedAt = media.CreatedAt
        }, null);

        var fs = File.OpenRead(fullPath);
        var dto = new MediaDto
        {
            Id = media.Id,
            FileName = media.FileName,
            FilePath = media.FilePath,
            FileType = media.FileType,
            FileSizeBytes = media.FileSizeBytes,
            ModuleType = media.ModuleType,
            CreatedAt = media.CreatedAt
        };
        return (dto, fs);
    }

    public async Task DeleteAsync(Guid id)
    {
        await _repo.DeleteByIdAsync(id);
    }
}
