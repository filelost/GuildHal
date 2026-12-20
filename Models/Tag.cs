using System.ComponentModel.DataAnnotations;

namespace GuildHal.Models
{
    public class Tag
    {
        [Key] public int Id { get; set; }
        [Required, StringLength(60)] public string Name { get; set; }
        [Required, StringLength(80)] public string Slug { get; set; }
    }
}
