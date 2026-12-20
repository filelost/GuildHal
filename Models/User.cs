using System;
using System.ComponentModel.DataAnnotations;

namespace GuildHal.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(80)]
        public string DisplayName { get; set; }

        [StringLength(500)]
        public string AvatarUrl { get; set; }

        [StringLength(500)]
        public string CoverUrl { get; set; }

        [StringLength(300)]
        public string Bio { get; set; }

        [Required, StringLength(254)]
        public string Email { get; set; }

        [Required, StringLength(128)]
        public string PasswordHash { get; set; }

        [Required, StringLength(64)]
        public string PasswordSalt { get; set; }

        [Required, StringLength(20)]
        public string Role { get; set; }

        public int RoleId { get; set; }

        [Required, StringLength(20)]
        public string Status { get; set; }

        public DateTime? BannedUntil { get; set; }

        public DateTime? MutedUntil { get; set; }
        public DateTime? PasswordChangedAt { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
