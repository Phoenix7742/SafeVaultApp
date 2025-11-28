// Controllers/AdminController.cs
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeVaultApp.Data;         // <-- User entity lives here
using SafeVaultApp.Models;
using SafeVaultApp.Repositories;

namespace SafeVaultApp.Controllers
{
    [ApiController]
    [Route("admin")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly UserRepository _repo;

        public AdminController(UserRepository repo) => _repo = repo ?? throw new ArgumentNullException(nameof(repo));

        // Create a new user (admin creates user and sets initial role)
        [HttpPost("users")]
        public async Task<IActionResult> CreateUser([FromBody] AdminCreateUserDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var username = dto.Username?.Trim();
            var email = dto.Email?.Trim().ToLowerInvariant();
            var password = dto.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                return BadRequest(new { message = "Username, email and password are required." });

            var exists = await _repo.GetByUsernameAsync(username);
            if (exists != null) return Conflict(new { message = "Username already exists" });

            var role = string.IsNullOrWhiteSpace(dto.Role) ? "User" : dto.Role.Trim();

            // Validate allowed roles server-side
            var allowed = new[] { "User", "Admin" };
            if (!allowed.Contains(role))
                return BadRequest(new { message = "Invalid role" });

            // Use a different variable name to avoid confusion with ControllerBase.User
            var userEntity = new User
            {
                Username = username,
                Email = email,
                Role = role
            };

            var created = await _repo.AddUserEntityAsync(userEntity, password);

            return CreatedAtAction(nameof(GetUser),
                new { id = created.Id },
                new { id = created.Id, username = created.Username, role = created.Role });
        }

        // Assign or change role
        [HttpPut("users/{id}/role")]
        public async Task<IActionResult> SetRole(int id, [FromBody] AdminSetRoleDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var role = dto.Role?.Trim();
            if (string.IsNullOrWhiteSpace(role)) return BadRequest(new { message = "Role is required" });

            var allowed = new[] { "User", "Admin" };
            if (!allowed.Contains(role)) return BadRequest(new { message = "Invalid role" });

            try
            {
                await _repo.UpdateUserRoleAsync(id, role);
            }
            catch (InvalidOperationException)
            {
                return NotFound(new { message = "User not found" });
            }

            return NoContent();
        }

        // Read user (for admin UI)
        [HttpGet("users/{id}")]
        public async Task<IActionResult> GetUser(int id)
        {
            var user = await _repo.GetByIdAsync(id);
            if (user == null) return NotFound();
            return Ok(new
            {
                id = user.Id,
                username = user.Username,
                email = user.Email,
                role = user.Role,
                createdAt = user.CreatedAt
            });
        }
    }
}