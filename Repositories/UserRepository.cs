// SafeVaultApp/Repositories/UserRepository.cs
using System;
using System.Data.Common;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SafeVaultApp.Data;
using SafeVaultApp.Models;

namespace SafeVaultApp.Repositories
{
    public class UserRepository
    {
        private readonly ApplicationDbContext _db;
        private readonly PasswordHasher<User> _passwordHasher;
        private readonly IConfiguration _configuration;

        public UserRepository(ApplicationDbContext db, IConfiguration configuration)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _passwordHasher = new PasswordHasher<User>();
        }

        // Recommended: EF Core LINQ (works with InMemory and relational providers)
        public async Task<User?> GetByUsernameAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return null;
            var normalized = username.Trim();
            return await _db.Users.FirstOrDefaultAsync(u => u.Username == normalized);
        }

        // Get user by id
        public async Task<User?> GetByIdAsync(int id)
        {
            return await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        }

        // ADO.NET approach. Only use when you have a relational provider or a real connection string.
        // This method will:
        //  - Use the DbContext's relational connection when available
        //  - Otherwise open a SqlConnection using the configured DefaultConnection
        public async Task<User?> GetByUsernameWithAdoNetAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return null;
            var trimmed = username.Trim();

            // If the EF provider is relational, prefer the DbConnection from the context
            if (_db.Database.IsRelational())
            {
                DbConnection? conn = _db.Database.GetDbConnection();
                await using (conn)
                {
                    await conn.OpenAsync();

                    await using var cmd = conn.CreateCommand();
                    cmd.CommandText = "SELECT Id, Username, Email, PasswordHash, CreatedAt, Role FROM Users WHERE Username = @u";
                    var param = cmd.CreateParameter();
                    param.ParameterName = "@u";
                    param.Value = trimmed;
                    cmd.Parameters.Add(param);

                    await using var reader = await cmd.ExecuteReaderAsync();
                    if (!await reader.ReadAsync()) return null;

                    return new User
                    {
                        Id = reader.GetInt32(0),
                        Username = reader.GetString(1),
                        Email = reader.GetString(2),
                        PasswordHash = reader.GetString(3),
                        CreatedAt = reader.GetDateTime(4),
                        Role = reader.IsDBNull(5) ? "User" : reader.GetString(5)
                    };
                }
            }

            // If not relational (e.g., InMemory), try opening a SqlConnection using configuration.
            // This requires a valid connection string in appsettings (DefaultConnection).
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                // No relational provider and no connection string — fall back to LINQ
                return await GetByUsernameAsync(trimmed);
            }

            await using var sqlConn = new SqlConnection(connectionString);
            await sqlConn.OpenAsync();

            await using var sqlCmd = new SqlCommand(
                "SELECT Id, Username, Email, PasswordHash, CreatedAt, Role FROM Users WHERE Username = @u",
                sqlConn);

            sqlCmd.Parameters.Add(new SqlParameter("@u", System.Data.SqlDbType.NVarChar, 50) { Value = trimmed });

            await using var sqlReader = await sqlCmd.ExecuteReaderAsync();
            if (!await sqlReader.ReadAsync()) return null;

            return new User
            {
                Id = sqlReader.GetInt32(0),
                Username = sqlReader.GetString(1),
                Email = sqlReader.GetString(2),
                PasswordHash = sqlReader.GetString(3),
                CreatedAt = sqlReader.GetDateTime(4),
                Role = sqlReader.IsDBNull(5) ? "User" : sqlReader.GetString(5)
            };
        }

        // Create a new user from a DTO (hashes password and enforces uniqueness)
        public async Task<User> CreateAsync(RegisterDto dto)
        {
            if (dto is null) throw new ArgumentNullException(nameof(dto));
            if (string.IsNullOrWhiteSpace(dto.Username)) throw new ArgumentException("Username is required", nameof(dto));
            if (string.IsNullOrWhiteSpace(dto.Email)) throw new ArgumentException("Email is required", nameof(dto));
            if (string.IsNullOrWhiteSpace(dto.Password)) throw new ArgumentException("Password is required", nameof(dto));

            var normalizedUsername = dto.Username.Trim();
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();

            var exists = await _db.Users.AnyAsync(u => u.Username == normalizedUsername || u.Email == normalizedEmail);
            if (exists) throw new InvalidOperationException("A user with the same username or email already exists.");

            var user = new User
            {
                Username = normalizedUsername,
                Email = normalizedEmail,
                CreatedAt = DateTime.UtcNow,
                Role = "User" // server-side default role
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            return user;
        }

        // Add an existing user entity (hashes provided plaintext password)
        public async Task<User> AddUserEntityAsync(User user, string plainPassword)
        {
            if (user is null) throw new ArgumentNullException(nameof(user));
            if (string.IsNullOrWhiteSpace(plainPassword)) throw new ArgumentException("Password required", nameof(plainPassword));

            user.Username = user.Username?.Trim() ?? throw new ArgumentException("Username required", nameof(user));
            user.Email = user.Email?.Trim().ToLowerInvariant() ?? throw new ArgumentException("Email required", nameof(user));
            user.PasswordHash = _passwordHasher.HashPassword(user, plainPassword);
            user.CreatedAt = DateTime.UtcNow;
            user.Role ??= "User";

            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            return user;
        }

        // Update a user's role (admin-only callers should use this)
        public async Task UpdateUserRoleAsync(int userId, string role)
        {
            if (string.IsNullOrWhiteSpace(role)) throw new ArgumentException("Role required", nameof(role));

            var user = await GetByIdAsync(userId) ?? throw new InvalidOperationException("User not found");
            user.Role = role.Trim();
            _db.Users.Update(user);
            await _db.SaveChangesAsync();
        }

        // Check whether any user exists with the given role
        public async Task<bool> AnyUserWithRoleAsync(string role)
        {
            if (string.IsNullOrWhiteSpace(role)) return false;
            return await _db.Users.AnyAsync(u => u.Role == role);
        }
    }
}