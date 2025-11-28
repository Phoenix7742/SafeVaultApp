// SafeVaultApp/Data/User.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SafeVaultApp.Data
{
    /// <summary>
    /// Represents an application user. Passwords are stored only as salted hashes.
    /// </summary>
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required, MinLength(3), MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// PasswordHash stores the salted hash produced by a vetted password hasher.
        /// Never store plaintext passwords.
        /// </summary>
        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public string? Role { get; set; } = "User";

        /// <summary>
        /// Optional: date the account was created.
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Simple financial report entity tied to a user. Keep domain models minimal and explicit.
    /// </summary>
    public class FinancialReport
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public DateTime ReportDate { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Balance { get; set; }

        [MaxLength(1000)]
        public string Notes { get; set; } = string.Empty;
    }
}