// SafeVaultApp/Models/LoginDto.cs
using System.ComponentModel.DataAnnotations;

namespace SafeVaultApp.Models
{
    public class LoginDto
    {
        [Required, MinLength(3), MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required, MinLength(8), MaxLength(128)]
        public string Password { get; set; } = string.Empty;
    }
}