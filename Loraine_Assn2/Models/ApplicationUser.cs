using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Loraine_Assn2.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [StringLength(10)]
        public string Gender { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string EncryptedNRIC { get; set; } = string.Empty;

        [Required]
        public DateTime DateOfBirth { get; set; }

        [StringLength(500)]
        public string? ResumePath { get; set; }

        [StringLength(2000)]
        public string? WhoAmI { get; set; }

        public DateTime? LastPasswordChangedDate { get; set; }
        public DateTime? AccountLockedUntil { get; set; }
        public int FailedLoginAttempts { get; set; }
        public string? CurrentSessionId { get; set; }
        public DateTime? SessionCreatedAt { get; set; }
    }
}
