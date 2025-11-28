// SafeVaultApp/Models/RegisterDto.cs
using System.ComponentModel.DataAnnotations;

namespace SafeVaultApp.Models
{
    /// <summary>
    /// DTO used for user registration. Server side validation attributes enforce constraints.
    /// </summary>
    public class RegisterDto
    {
        [Required, MinLength(3), MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(8), MaxLength(128)]
        public string Password { get; set; } = string.Empty;
    }
}