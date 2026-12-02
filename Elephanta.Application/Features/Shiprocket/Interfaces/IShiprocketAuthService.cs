namespace Elephanta.Application.Features.Shiprocket.Interfaces;

public interface IShiprocketAuthService
{
    Task<string> GenerateTokenAsync(CancellationToken cancellationToken = default);

    void InvalidateToken(string token);
}
