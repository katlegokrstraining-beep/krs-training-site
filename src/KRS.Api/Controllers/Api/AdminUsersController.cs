using KRS.Api.Authorization;
using KRS.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KRS.Api.Controllers.Api;

[ApiController]
[Authorize(Policy = "SystemAdministratorsOnly")]
[Route("api/admin/users")]
public class AdminUsersController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public AdminUsersController(
        UserManager<IdentityUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<AdminUserResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<AdminUserResponseDto>>> GetUsers(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
            return BadRequest(new { message = "Page must be at least 1 and pageSize must be between 1 and 100." });

        if (!string.IsNullOrWhiteSpace(role) && !KrsRoles.All.Contains(role.Trim(), StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "The requested role is not a recognised KRS role." });

        var query = _userManager.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(role))
        {
            var usersInRole = await _userManager.GetUsersInRoleAsync(role.Trim());
            var userIds = usersInRole.Select(user => user.Id).ToArray();
            query = query.Where(user => userIds.Contains(user.Id));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(user =>
                (user.Email != null && user.Email.Contains(term)) ||
                (user.UserName != null && user.UserName.Contains(term)));
        }

        var users = await query
            .OrderBy(user => user.Email)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var results = new List<AdminUserResponseDto>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            results.Add(ToResponse(user, roles));
        }

        return Ok(results);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(AdminUserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminUserResponseDto>> GetUser(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        return Ok(ToResponse(user, await _userManager.GetRolesAsync(user)));
    }

    [HttpPost]
    [ProducesResponseType(typeof(AdminUserResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdminUserResponseDto>> CreateUser(
        AdminUserCreateDto request)
    {
        var email = request.Email.Trim();
        var requestedRoles = NormalizeRoles(request.Roles);

        if (requestedRoles.Count == 0)
            return BadRequest(new { message = "Assign at least one role to the new account." });

        var invalidRoles = requestedRoles
            .Where(role => !KrsRoles.All.Contains(role, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (invalidRoles.Count > 0)
            return BadRequest(new { message = $"Unknown KRS role(s): {string.Join(", ", invalidRoles)}." });

        if (await _userManager.FindByEmailAsync(email) is not null)
            return Conflict(new { message = "An account with this email address already exists." });

        var user = new IdentityUser
        {
            UserName = email,
            Email = email,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
                ? null
                : request.PhoneNumber.Trim(),
            EmailConfirmed = true,
            LockoutEnabled = true
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return BadRequest(new { errors = createResult.Errors.Select(error => error.Description) });

        var roleResult = await _userManager.AddToRolesAsync(user, requestedRoles);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return BadRequest(new { errors = roleResult.Errors.Select(error => error.Description) });
        }

        return CreatedAtAction(
            nameof(GetUser),
            new { id = user.Id },
            ToResponse(user, requestedRoles));
    }

    [HttpPut("{id}/roles")]
    [ProducesResponseType(typeof(AdminUserResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminUserResponseDto>> UpdateRoles(
        string id,
        AdminUserRolesUpdateDto request)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        var requestedRoles = NormalizeRoles(request.Roles);
        if (requestedRoles.Count == 0)
            return BadRequest(new { message = "An account must retain at least one role." });

        var invalidRoles = requestedRoles
            .Where(role => !KrsRoles.All.Contains(role, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (invalidRoles.Count > 0)
            return BadRequest(new { message = $"Unknown KRS role(s): {string.Join(", ", invalidRoles)}." });

        var currentRoles = await _userManager.GetRolesAsync(user);
        var isRemovingSystemAdministrator =
            currentRoles.Contains(KrsRoles.SystemAdministrator) &&
            !requestedRoles.Contains(KrsRoles.SystemAdministrator);

        if (isRemovingSystemAdministrator)
        {
            if (user.Id == _userManager.GetUserId(User))
                return BadRequest(new { message = "You cannot remove your own System Administrator role." });

            if (await CountSystemAdministratorsAsync() <= 1)
                return BadRequest(new { message = "The last System Administrator role cannot be removed." });
        }

        var rolesToRemove = currentRoles
            .Where(role => !requestedRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
            .ToArray();
        var rolesToAdd = requestedRoles
            .Where(role => !currentRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
            .ToArray();

        if (rolesToRemove.Length > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded)
                return BadRequest(new { errors = removeResult.Errors.Select(error => error.Description) });
        }

        if (rolesToAdd.Length > 0)
        {
            var addResult = await _userManager.AddToRolesAsync(user, rolesToAdd);
            if (!addResult.Succeeded)
            {
                // Restore the previous role set if adding a requested role fails.
                await _userManager.RemoveFromRolesAsync(user, rolesToAdd);
                if (rolesToRemove.Length > 0)
                    await _userManager.AddToRolesAsync(user, rolesToRemove);

                return BadRequest(new { errors = addResult.Errors.Select(error => error.Description) });
            }
        }

        return Ok(ToResponse(user, requestedRoles));
    }

    [HttpPost("{id}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        if (user.Id == _userManager.GetUserId(User))
            return BadRequest(new { message = "You cannot deactivate your own account." });

        if (await _userManager.IsInRoleAsync(user, KrsRoles.SystemAdministrator) &&
            await CountSystemAdministratorsAsync() <= 1)
            return BadRequest(new { message = "The last System Administrator account cannot be deactivated." });

        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(error => error.Description) });

        return NoContent();
    }

    [HttpPost("{id}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        user.LockoutEnd = null;
        user.AccessFailedCount = 0;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(error => error.Description) });

        return NoContent();
    }

    [HttpPost("{id}/reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(
        string id,
        AdminUserPasswordResetDto request)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(
            user, resetToken, request.NewPassword);

        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(error => error.Description) });

        return NoContent();
    }

    [HttpGet("roles")]
    [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
    public ActionResult<IEnumerable<string>> GetAvailableRoles()
    {
        return Ok(KrsRoles.All);
    }

    private async Task<int> CountSystemAdministratorsAsync()
    {
        var administrators = await _userManager.GetUsersInRoleAsync(
            KrsRoles.SystemAdministrator);
        return administrators.Count;
    }

    private static List<string> NormalizeRoles(IEnumerable<string>? roles)
    {
        return (roles ?? [])
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => KrsRoles.All.FirstOrDefault(
                knownRole => string.Equals(
                    knownRole, role.Trim(), StringComparison.OrdinalIgnoreCase)) ?? role.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static AdminUserResponseDto ToResponse(
        IdentityUser user,
        IEnumerable<string> roles)
    {
        var isLocked = user.LockoutEnd.HasValue &&
                       user.LockoutEnd.Value > DateTimeOffset.UtcNow;

        return new AdminUserResponseDto
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Roles = roles.OrderBy(role => role).ToList(),
            IsActive = !isLocked,
            LockoutEndUtc = user.LockoutEnd,
            AccessFailedCount = user.AccessFailedCount
        };
    }
}
