using System.ComponentModel.DataAnnotations;

namespace GuildHal.Models
{
    public class Category
    {
        [Key] public int Id { get; set; }
        [Required, StringLength(80)] public string GameName { get; set; }
        [Required, StringLength(100)] public string Slug { get; set; }
    }
}
