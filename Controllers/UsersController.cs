using Microsoft.AspNetCore.Mvc;
using UserManagementAPI.DTOs;
using UserManagementAPI.Models;
using UserManagementAPI.Repositories;

namespace UserManagementAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _repo;
    private readonly ILogger<UsersController> _logger;

    public UsersController(IUserRepository repo, ILogger<UsersController> logger)
    {
        _repo = repo;
        _logger = logger;
    }

    // GET: api/users?page=1&pageSize=25&isActive=true&search=olena
    [HttpGet]
    [ResponseCache(Duration = 30, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "page", "pageSize", "isActive", "search" })]
    public async Task<ActionResult<object>> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] bool? isActive = null,
        [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        page = Math.Clamp(page, 1, 10_000);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var (items, total) = await _repo.GetPageAsync(page, pageSize, isActive, search, ct);

        return Ok(new
        {
            page,
            pageSize,
            total,
            items
        });
    }

    // GET: api/users/{id}
    [HttpGet("{id:guid}")]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any, VaryByHeader = "Accept")]
    public async Task<ActionResult<User>> GetUser(Guid id, CancellationToken ct)
    {
        var user = await _repo.GetByIdAsync(id, ct);
        if (user is null) return NotFound();
        return Ok(user);
    }

    // POST: api/users
    [HttpPost]
    public async Task<ActionResult<User>> CreateUser([FromBody] CreateUserDto dto, CancellationToken ct)
    {
        // ModelState invalid => automatic 400 via [ApiController]
        var username = dto.Username.Trim();
        var email = dto.Email.Trim();
        var fullName = dto.FullName?.Trim();

        // Uniqueness checks (fast because repo is indexed)
        if (await _repo.ExistsByUsernameAsync(username, ct))
            return Conflict(new { message = "Username already exists." });

        if (await _repo.ExistsByEmailAsync(email, ct))
            return Conflict(new { message = "Email already exists." });

        var user = new User
        {
            Username = username,
            Email = email,
            FullName = fullName
        };

        var created = await _repo.CreateAsync(user, ct);
        _logger.LogInformation("User {UserId} created.", created.Id);

        return CreatedAtAction(nameof(GetUser), new { id = created.Id }, created);
    }

    // PUT: api/users/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserDto dto, CancellationToken ct)
    {
        var existing = await _repo.GetByIdAsync(id, ct);
        if (existing is null) return NotFound();

        var newUsername = dto.Username.Trim();
        var newEmail = dto.Email.Trim();

        // Only check uniqueness if changed
        if (!string.Equals(existing.Username, newUsername, StringComparison.OrdinalIgnoreCase)
            && await _repo.ExistsByUsernameAsync(newUsername, ct))
            return Conflict(new { message = "Username already exists." });

        if (!string.Equals(existing.Email, newEmail, StringComparison.OrdinalIgnoreCase)
            && await _repo.ExistsByEmailAsync(newEmail, ct))
            return Conflict(new { message = "Email already exists." });

        existing.Username = newUsername;
        existing.Email = newEmail;
        existing.FullName = dto.FullName?.Trim();
        existing.IsActive = dto.IsActive;

        var ok = await _repo.UpdateAsync(existing, ct);
        if (!ok) return NotFound();

        _logger.LogInformation("User {UserId} updated.", id);
        return NoContent();
    }

    // DELETE: api/users/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteUser(Guid id, CancellationToken ct)
    {
        var deleted = await _repo.DeleteAsync(id, ct);
        if (!deleted) return NotFound();

        _logger.LogInformation("User {UserId} deleted.", id);
        return NoContent();
    }
}
