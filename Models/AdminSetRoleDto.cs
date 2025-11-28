using System.ComponentModel.DataAnnotations;
namespace SafeVaultApp.Models
{
    public class AdminSetRoleDto
    {
        [Required]
        public string Role { get; set; } = string.Empty;
    }
}
