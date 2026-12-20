using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GuildHal.Models
{
    public class Post
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Title { get; set; }

        [Required, StringLength(5000)]
        public string Body { get; set; }

        [Required, StringLength(40)]
        public string Category { get; set; }

        public int CategoryId { get; set; }

        [StringLength(500)]
        public string ImageUrl { get; set; }

        [Required, StringLength(80)]
        public string Author { get; set; }

        [StringLength(300)]
        public string AuthorRole { get; set; }

        [StringLength(500)]
        public string AvatarUrl { get; set; }

        public int Likes { get; set; }
        public int Comments { get; set; }
        public DateTime CreatedAt { get; set; }

        [Required, StringLength(20)]
        public string Status { get; set; }

        [StringLength(1000)]
        public string RejectReason { get; set; }

        public int? ApprovedBy { get; set; }
        public int? AuthorId { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool IsFeatured { get; set; }

        [NotMapped]
        public string TimeLabel
        {
            get
            {
                var elapsed = DateTime.UtcNow - CreatedAt;
                if (elapsed.TotalMinutes < 60) return Math.Max(1, (int)elapsed.TotalMinutes) + " phút trước";
                if (elapsed.TotalHours < 24) return (int)elapsed.TotalHours + " giờ trước";
                return (int)elapsed.TotalDays + " ngày trước";
            }
        }
    }
}
