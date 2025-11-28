using System.ComponentModel.DataAnnotations;
namespace SafeVaultApp.Models
{
    public class AdminCreateUserDto
    {
        [Required, MinLength(3), MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(8), MaxLength(128)]
        public string Password { get; set; } = string.Empty;

        // Optional: admin may set initial role (validated server-side)
        public string? Role { get; set; }
    }
}
