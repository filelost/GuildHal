using System;
using System.ComponentModel.DataAnnotations;

namespace GuildHal.Models
{
    public class PostReaction { [Key] public int Id { get; set; } public int PostId { get; set; } public int UserId { get; set; } [Required, StringLength(20)] public string ReactionType { get; set; } public DateTime CreatedAt { get; set; } }
    public class Bookmark { [Key] public int Id { get; set; } public int PostId { get; set; } public int UserId { get; set; } public DateTime CreatedAt { get; set; } }
    public class AbuseReport
    {
        [Key] public int Id { get; set; }
        public int? PostId { get; set; }
        public int? CommentId { get; set; }
        public int ReporterId { get; set; }
        [Required, StringLength(1000)] public string Reason { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
