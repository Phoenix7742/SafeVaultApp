// Services/AuthService.cs
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using SafeVaultApp.Repositories;

namespace SafeVaultApp.Services
{
    public class AuthService
    {
        private readonly UserRepository _repo;
        private readonly IPasswordHasherService _hasher;
        private readonly IHttpContextAccessor _http;

        public AuthService(UserRepository repo, IPasswordHasherService hasher, IHttpContextAccessor http)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
            _hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));
            _http = http ?? throw new ArgumentNullException(nameof(http));
        }

        public async Task<bool> SignInAsync(string username, string password)
        {
            // Validate inputs to avoid null/trim warnings and early return on bad input
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                return false;

            var user = await _repo.GetByUsernameAsync(username.Trim());
            if (user == null) return false;

            if (!_hasher.Verify(user.PasswordHash, password)) return false;

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
                new Claim(ClaimTypes.Role, user.Role ?? "User")
            };

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));

            var ctx = _http.HttpContext;
            if (ctx == null) return false; // guard against null HttpContext in background scenarios

            await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
            return true;
        }

        public async Task SignOutAsync()
        {
            var ctx = _http.HttpContext;
            if (ctx != null)
            {
                await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        }
    }
}