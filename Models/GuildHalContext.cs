using System.Data.Entity;

namespace GuildHal.Models
{
    public class GuildHalContext : DbContext
    {
        public GuildHalContext() : base("GuildHalDb") { }

        public DbSet<Post> Posts { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<Comment> CommunityComments { get; set; }
        public DbSet<PostReaction> PostReactions { get; set; }
        public DbSet<Bookmark> Bookmarks { get; set; }
        public DbSet<AbuseReport> AbuseReports { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Post>().Property(p => p.Title).IsUnicode(true);
            modelBuilder.Entity<Post>().Property(p => p.Body).IsUnicode(true);
            modelBuilder.Entity<Post>().Property(p => p.Body).IsMaxLength();
            modelBuilder.Entity<Post>().Property(p => p.Category).IsUnicode(true);
            modelBuilder.Entity<Post>().Property(p => p.Author).IsUnicode(true);
            modelBuilder.Entity<User>().Property(u => u.DisplayName).IsUnicode(true);
            modelBuilder.Entity<User>().Property(u => u.Email).IsUnicode(false);
            modelBuilder.Entity<User>().Property(u => u.Role).IsUnicode(false);
            modelBuilder.Entity<User>().Property(u => u.Status).IsUnicode(false);
            modelBuilder.Entity<Post>().Property(p => p.Status).IsUnicode(false);
            base.OnModelCreating(modelBuilder);
        }
    }
}
