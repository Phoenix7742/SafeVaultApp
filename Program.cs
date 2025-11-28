using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SafeVaultApp.Controllers;
using SafeVaultApp.Data;
using SafeVaultApp.Repositories;
using SafeVaultApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// Read connection string; if none provided, fall back to InMemory for local/dev
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(connectionString));
}
else
{
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseInMemoryDatabase("SafeVaultApp"));
}

// Register application services and repositories
builder.Services.AddScoped<UserRepository>();
builder.Services.AddSingleton<InputSanitizer>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddHttpContextAccessor();

// Register password hasher implementation (choose Argon2 or BCrypt implementation you added)
builder.Services.AddScoped<IPasswordHasherService, Argon2PasswordHasher>();

// Authentication and authorization
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/account/login";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        // You can tune cookie expiration and sliding expiration here
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Seed an admin user (optional, safe to run when using InMemory or relational DB)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var repo = services.GetRequiredService<UserRepository>();
    var hasher = services.GetRequiredService<IPasswordHasherService>();

    // Minimal safe seeding: only create admin if none exists
    try
    {
        var adminExists = repo.AnyUserWithRoleAsync("Admin").GetAwaiter().GetResult();
        if (!adminExists)
        {
            var admin = new SafeVaultApp.Data.User
            {
                Username = "admin",
                Email = "admin@example.com",
                Role = "Admin"
            };
            // Use a strong password and change it after first login
            repo.AddUserEntityAsync(admin, "ChangeThisAdminPassword123!").GetAwaiter().GetResult();
        }
    }
    catch
    {
        // If seeding fails (e.g., DB not available), continue without blocking startup.
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();   // serve wwwroot static files

app.UseRouting();

// Authentication must come before Authorization and before endpoints that require auth
app.UseAuthentication();
app.UseAuthorization();

// Map controllers and Razor pages
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();

public partial class Program { }