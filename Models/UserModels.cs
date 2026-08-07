using System.ComponentModel.DataAnnotations;

namespace ElsewedyQRCodeApp.Models
{
    // A registered account with real credential verification (currently: administrators only).
    // Addresses with no row here fall back to the existing self-service Employee access.
    public class User
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(256)]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Role { get; set; } = "Employee";

        public int FailedLoginAttempts { get; set; }

        public DateTime? LockoutEnd { get; set; }
    }
}
