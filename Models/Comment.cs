using System;
using System.ComponentModel.DataAnnotations;

namespace GuildHal.Models
{
    public class Comment
    {
        [Key] public int Id { get; set; }
        public int PostId { get; set; }
        public int UserId { get; set; }
        [Required, StringLength(2000)] public string Content { get; set; }
        public bool IsHidden { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
