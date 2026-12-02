using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using Elephanta.Application.Features.Shiprocket.DTOs;
using Elephanta.Application.Features.Shiprocket.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Elephanta.Infrastructure.Services;

public sealed class ShiprocketAuthService : IShiprocketAuthService
{
    private const string TokenCacheKey = "Shiprocket:AuthToken";
    private static readonly HttpClient HttpClient = new();
    private static readonly TimeSpan CacheSafetyWindow = TimeSpan.FromMinutes(5);
    private readonly IConfiguration _configuration;
    private readonly IMemoryCache _memoryCache;
    private readonly SemaphoreSlim _tokenSemaphore = new(1, 1);

    public ShiprocketAuthService(IConfiguration configuration, IMemoryCache memoryCache)
    {
        _configuration = configuration;
        _memoryCache = memoryCache;
    }

    public async Task<string> GenerateTokenAsync(CancellationToken cancellationToken = default)
    {
        if (TryGetCachedToken(out var cachedToken))
        {
            return cachedToken;
        }

        await _tokenSemaphore.WaitAsync(cancellationToken);
        try
        {
            if (TryGetCachedToken(out cachedToken))
            {
                return cachedToken;
            }

            var token = await RequestTokenAsync(cancellationToken);
            var expiration = GetTokenExpiration(token);
            if (expiration is not null)
            {
                var cacheExpiration = expiration.Value - CacheSafetyWindow;
                if (cacheExpiration > DateTimeOffset.UtcNow)
                {
                    _memoryCache.Set(
                        TokenCacheKey,
                        token,
                        new MemoryCacheEntryOptions { AbsoluteExpiration = cacheExpiration });
                }
            }

            return token;
        }
        finally
        {
            _tokenSemaphore.Release();
        }
    }

    public void InvalidateToken(string token)
    {
        if (TryGetCachedToken(out var cachedToken) &&
            string.Equals(cachedToken, token, StringComparison.Ordinal))
        {
            _memoryCache.Remove(TokenCacheKey);
        }
    }

    private bool TryGetCachedToken(out string token)
    {
        if (_memoryCache.TryGetValue(TokenCacheKey, out string? cachedToken) &&
            !string.IsNullOrWhiteSpace(cachedToken))
        {
            token = cachedToken;
            return true;
        }

        token = string.Empty;
        return false;
    }

    private async Task<string> RequestTokenAsync(CancellationToken cancellationToken)
    {
        var baseUrl = _configuration["Shiprocket:BaseUrl"];
        var email = _configuration["Shiprocket:ApiUser"];
        var password = _configuration["Shiprocket:ApiPassword"];

        if (string.IsNullOrWhiteSpace(baseUrl) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Shiprocket configuration is incomplete.");
        }

        var endpoint = new Uri($"{baseUrl.TrimEnd('/')}/auth/login");
        using var response = await HttpClient.PostAsJsonAsync(
            endpoint,
            new { email, password },
            cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GenerateTokenResponse>(
            cancellationToken: cancellationToken);

        return string.IsNullOrWhiteSpace(result?.Token)
            ? throw new InvalidOperationException("Shiprocket did not return an authentication token.")
            : result.Token;
    }

    private static DateTimeOffset? GetTokenExpiration(string token)
    {
        try
        {
            var validTo = new JwtSecurityTokenHandler().ReadJwtToken(token).ValidTo;
            return validTo == DateTime.MinValue ? null : new DateTimeOffset(validTo, TimeSpan.Zero);
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (SecurityTokenException)
        {
            return null;
        }
    }
}
