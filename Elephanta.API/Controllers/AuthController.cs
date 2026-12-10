using Elephanta.Application.Common;
using Elephanta.Application.Features.Authentication.DTOs;
using Elephanta.Application.Features.Authentication.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elephanta.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }


    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        try
        {
            // Set the role to "User" for all new registrations
            req.Role = "User";

            req.Email = req.Email?.Trim();
            req.FirstName = req.FirstName?.Trim();
            req.MiddleName = req.MiddleName?.Trim();
            req.LastName = req.LastName?.Trim();
            if (!string.IsNullOrWhiteSpace(req.PhoneNumber))
            {
                req.PhoneNumber = StringHelper.GetDigitsOnly(req.PhoneNumber);
            }

            var resp = await _authService.RegisterAsync(req);
            return Ok(resp);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        try
        {
            var resp = await _authService.LoginAsync(req);
            return Ok(resp);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }

    [AllowAnonymous]
    [HttpPost("refresh-token")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest req)
    {
        try
        {
            var resp = await _authService.RefreshTokenAsync(req.RefreshToken);
            return Ok(resp);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest req)
    {
        await _authService.LogoutAsync(req.RefreshToken);
        return NoContent();
    }
}
