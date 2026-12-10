using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Elephanta.API.Helpers;
using Elephanta.Application.Features.Authentication.DTOs;
using Elephanta.Application.Features.Authentication.Interfaces;
using Elephanta.Domain.Constants;
using Elephanta.Application.Features.Authentication.Services;
using Elephanta.Application.Common;

namespace Elephanta.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AuthorizationPolicies.UserOrAdmin)]
[ApiExplorerSettings(GroupName = "User")]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IUserAddressService _addressService;

    public UserController(IUserService userService, IUserAddressService addressService)
    {
        _userService = userService;
        _addressService = addressService;
    }

    // Validate password strength. Returns list of error messages (empty if valid).
    private static List<string> ValidatePassword(string? password)
    {
        var errors = new List<string>();
        if (string.IsNullOrEmpty(password))
        {
            errors.Add("Password is required.");
            return errors;
        }

        if (password.Length < 8)
            errors.Add("Password must be at least 8 characters long.");

        if (!password.Any(char.IsUpper))
            errors.Add("Password must contain at least one uppercase letter.");

        if (!password.Any(char.IsLower))
            errors.Add("Password must contain at least one lowercase letter.");

        if (!password.Any(char.IsDigit))
            errors.Add("Password must contain at least one digit.");

        const string special = "!@#$%^&*()-_+=[]{}|;:'\",.<>?/~`\\";
        if (!password.Any(c => special.Contains(c)))
            errors.Add("Password must contain at least one special character (e.g. !@#$%).");

        return errors;
    }

    /// <summary>
    /// Update user profile. Requires authenticated User or Admin role.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.UserOrAdmin)]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateUserRequest req)
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        if (!userId.HasValue) return Unauthorized(new ApiResponse(false, "Unauthorized"));

        var user = await _userService.GetByIdAsync(userId.Value);
        if (user == null) return NotFound(new ApiResponse(false, "User not found"));

        // apply updates
        if (req.FirstName != null) user.FirstName = req.FirstName?.Trim();
        if (req.MiddleName != null) user.MiddleName = req.MiddleName?.Trim();
        if (req.LastName != null) user.LastName = req.LastName?.Trim();
        if (req.PhoneNumber != null) 
        {
            user.PhoneNumber = StringHelper.GetDigitsOnly(req.PhoneNumber); 
        }
        if (req.Gender != null) user.Gender = req.Gender;
        if (req.DateOfBirth.HasValue) user.DateOfBirth = req.DateOfBirth.Value;

        user.UpdatedAt = DateTime.UtcNow;

        await _userService.UpdateAsync(user);

        return Ok(new ApiResponse(true, "Profile updated successfully"));
    }

    /// <summary>
    /// Change password for the authenticated user. Requires current (old) password.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.UserOrAdmin)]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        if (!userId.HasValue) return Unauthorized(new ApiResponse(false, "Unauthorized"));

        var user = await _userService.GetByIdAsync(userId.Value);
        if (user == null) return NotFound(new ApiResponse(false, "User not found"));

        if (string.IsNullOrWhiteSpace(req.OldPassword))
            return BadRequest(new ApiResponse(false, "OldPassword is required"));

        if (!PasswordHasher.Verify(req.OldPassword, user.PasswordHash))
            return Unauthorized(new ApiResponse(false, "Current password is incorrect"));

        var validationErrors = ValidatePassword(req.NewPassword);
        if (validationErrors.Any())
            return BadRequest(new ApiResponse(false, string.Join("; ", validationErrors)));

        user.PasswordHash = PasswordHasher.Hash(req.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;

        await _userService.UpdateAsync(user);
        return Ok(new ApiResponse(true, "Password changed successfully"));
    }

    /// <summary>
    /// Reset another user's password (admin only).
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpPut("users/{id}/password")]
    public async Task<IActionResult> AdminResetPassword(Guid id, [FromBody] ChangePasswordRequest req)
    {
        var user = await _userService.GetByIdAsync(id);
        if (user == null) return NotFound(new ApiResponse(false, "User not found"));

        if (string.IsNullOrWhiteSpace(req.NewPassword))
            return BadRequest(new ApiResponse(false, "NewPassword is required"));

        var validationErrors = ValidatePassword(req.NewPassword);
        if (validationErrors.Any())
            return BadRequest(new ApiResponse(false, string.Join("; ", validationErrors)));

        user.PasswordHash = PasswordHasher.Hash(req.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;

        await _userService.UpdateAsync(user);
        return Ok(new ApiResponse(true, "Password reset successfully"));
    }

    /// <summary>
    /// Get all users. Requires Admin role.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [ApiExplorerSettings(GroupName = "Admin")]
    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? name = null,
        [FromQuery] string? email = null,
        [FromQuery] string? phoneNumber = null,
        [FromQuery] string? sortOrder = "asc")
    {
        if (!string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(sortOrder, "desc", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ApiResponse(false, "sortOrder must be 'asc' or 'desc'"));
        }

        var pagedUsers = await _userService.GetCustomersAsync(
            pageNumber,
            pageSize,
            name,
            email,
            phoneNumber,
            string.Equals(sortOrder, "desc", StringComparison.OrdinalIgnoreCase));
        var response = new PagedResult<UserResponse>
        {
            Items = pagedUsers.Items.Select(user => new UserResponse
            {
                Id = user.Id,
                FirstName = user.FirstName,
                MiddleName = user.MiddleName,
                LastName = user.LastName,
                Gender = user.Gender,
                DateOfBirth = user.DateOfBirth,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Roles = user.UserRoles?
                    .Select(userRole => userRole.Role?.Name)
                    .Where(role => !string.IsNullOrWhiteSpace(role))
                    .Select(role => role!)
                    .Distinct()
                    .ToList() ?? new List<string>()
            }).ToList(),
            TotalCount = pagedUsers.TotalCount,
            PageNumber = pagedUsers.PageNumber,
            PageSize = pagedUsers.PageSize
        };

        return Ok(response);
    }

    /// <summary>
    /// Get current authenticated user's basic information.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.UserOrAdmin)]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser()
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        if (!userId.HasValue) return Unauthorized(new ApiResponse(false, "Unauthorized"));

        var user = await _userService.GetByIdAsync(userId.Value);
        if (user == null) return NotFound(new ApiResponse(false, "User not found"));

        var firstName = user.FirstName;
        var middleName = user.MiddleName;
        var lastName = user.LastName;

        var roles = user.UserRoles?
            .Select(ur => ur.Role?.Name)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r!)
            .Distinct()
            .ToList() ?? new List<string>();

        var resp = new UserResponse
        {
            Id = user.Id,
            FirstName = firstName,
            MiddleName = middleName,
            LastName = lastName,
            Gender = user.Gender,
            DateOfBirth = user.DateOfBirth,
            PhoneNumber = user.PhoneNumber,
            Email = user.Email,
            Roles = roles
        };

        return Ok(resp);
    }

    /// <summary>
    /// Create a new address for the authenticated user. Requires authenticated User or Admin role.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.UserOrAdmin)]
    [HttpPost("addresses")]
    public async Task<IActionResult> CreateAddress([FromBody] CreateUserAddressRequest req)
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        if (!userId.HasValue) return Unauthorized(new ApiResponse(false, "Unauthorized"));

        var addr = await _addressService.CreateAddressAsync(userId.Value, req);

        var resp = new UserAddressResponse
        {
            Id = addr.Id,
            AddressLine1 = addr.AddressLine1,
            AddressLine2 = addr.AddressLine2,
            City = addr.City,
            State = addr.State,
            PostalCode = addr.PostalCode,
            Country = addr.Country,
            IsPrimary = addr.IsPrimary
        };

        return CreatedAtAction(nameof(GetAddress), new { id = addr.Id }, resp);
    }

    /// <summary>
    /// Get addresses for the authenticated user. Requires authenticated User or Admin role.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.UserOrAdmin)]
    [HttpGet("addresses")]
    public async Task<IActionResult> GetAddresses()
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        if (!userId.HasValue) return Unauthorized(new ApiResponse(false, "Unauthorized"));

        var addrs = await _addressService.GetByUserAsync(userId.Value);
        var resp = addrs.Select(a => new UserAddressResponse
        {
            Id = a.Id,
            AddressLine1 = a.AddressLine1,
            AddressLine2 = a.AddressLine2,
            City = a.City,
            State = a.State,
            PostalCode = a.PostalCode,
            Country = a.Country,
            IsPrimary = a.IsPrimary
        }).ToList();

        return Ok(resp);
    }

    /// <summary>
    /// Get specific address by id for the authenticated user. Requires authenticated User or Admin role.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.UserOrAdmin)]
    [HttpGet("addresses/{id}")]
    public async Task<IActionResult> GetAddress(Guid id)
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        if (!userId.HasValue) return Unauthorized(new ApiResponse(false, "Unauthorized"));

        var addr = await _addressService.GetByIdAsync(id);
        if (addr == null || addr.UserId != userId.Value) return NotFound(new ApiResponse(false, "Address not found"));

        var resp = new UserAddressResponse
        {
            Id = addr.Id,
            AddressLine1 = addr.AddressLine1,
            AddressLine2 = addr.AddressLine2,
            City = addr.City,
            State = addr.State,
            PostalCode = addr.PostalCode,
            Country = addr.Country,
            IsPrimary = addr.IsPrimary
        };

        return Ok(resp);
    }

    /// <summary>
    /// Update an address for the authenticated user. Requires authenticated User or Admin role.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.UserOrAdmin)]
    [HttpPut("addresses/{id}")]
    public async Task<IActionResult> UpdateAddress(Guid id, [FromBody] UpdateUserAddressRequest req)
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        if (!userId.HasValue) return Unauthorized(new ApiResponse(false, "Unauthorized"));

        var a = await _addressService.GetByIdAsync(id);
        if (a == null || a.UserId != userId.Value) return NotFound(new ApiResponse(false, "Address not found"));

        await _addressService.UpdateAddressAsync(userId.Value, id, req);

        return Ok(new ApiResponse(true, "Address updated successfully"));
    }

    /// <summary>
    /// Delete an address belonging to the authenticated user.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.UserOrAdmin)]
    [HttpDelete("addresses/{id}")]
    public async Task<IActionResult> DeleteAddress(Guid id)
    {
        var userId = ClaimsHelper.GetUserIdFromClaims(User);
        if (!userId.HasValue) return Unauthorized(new ApiResponse(false, "Unauthorized"));

        var deleted = await _addressService.DeleteAddressAsync(userId.Value, id);
        if (!deleted) return NotFound(new ApiResponse(false, "Address not found"));

        return Ok(new ApiResponse(true, "Address deleted successfully"));
    }
}
