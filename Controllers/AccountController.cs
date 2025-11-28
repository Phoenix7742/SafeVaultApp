// Controllers/AccountController.cs
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeVaultApp.Data;
using SafeVaultApp.Models;
using SafeVaultApp.Repositories;
using SafeVaultApp.Services;

namespace SafeVaultApp.Controllers
{
    [ApiController]
    [Route("account")]
    public class AccountController : ControllerBase
    {
        private readonly UserRepository _repo;
        private readonly InputSanitizer _sanitizer;
        private readonly IPasswordHasherService _hasher;

        public AccountController(UserRepository repo, InputSanitizer sanitizer, IPasswordHasherService hasher)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
            _sanitizer = sanitizer ?? throw new ArgumentNullException(nameof(sanitizer));
            _hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));
        }

        [HttpPost("submit")]
        [AllowAnonymous]
        public async Task<IActionResult> Submit([FromForm] RegisterDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Sanitize free-form fields (username is constrained but sanitize anyway)
            var safeUsername = _sanitizer.SanitizePlainText(dto.Username);
            var safeEmail = dto.Email?.Trim() ?? string.Empty;

            var existing = await _repo.GetByUsernameAsync(safeUsername);
            if (existing != null)
            {
                return Conflict(new { message = "Username already exists" });
            }

            // Update the DTO with sanitized values before passing to repository
            dto.Username = safeUsername;
            dto.Email = safeEmail;

            // Use the repository method that handles hashing and validation
            var createdUser = await _repo.CreateAsync(dto);

            // Return minimal info; encode any user-supplied content in views (Razor does this by default)
            return Ok(new { message = "User created", userId = createdUser.Id });
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromForm] LoginDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var username = dto.Username?.Trim();
            if (string.IsNullOrWhiteSpace(username)) return BadRequest(new { message = "Username is required" });

            var user = await _repo.GetByUsernameAsync(username);
            if (user == null) return Unauthorized(new { message = "Invalid credentials" });

            if (!_hasher.Verify(user.PasswordHash, dto.Password)) return Unauthorized(new { message = "Invalid credentials" });

            var claims = new List<System.Security.Claims.Claim>
            {
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, user.Id.ToString()),
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, user.Username),
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Email, user.Email ?? string.Empty),
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, user.Role ?? "User")
            };

            var principal = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity(claims, Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme));            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            return Ok(new { message = "Signed in" });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok(new { message = "Signed out" });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("admin/tools")]
        public IActionResult AdminTools() => Ok(new { message = "Admin only" });
    }
}