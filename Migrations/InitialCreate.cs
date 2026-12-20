using System.Data.Entity.Migrations;

namespace GuildHal.Migrations
{
    internal sealed class Configuration : DbMigrationsConfiguration<GuildHal.Models.GuildHalContext>
    {
        public Configuration()
        {
            AutomaticMigrationsEnabled = true;
            AutomaticMigrationDataLossAllowed = false;
        }
    }

    public sealed class InitialCreate : DbMigration
    {
        public override void Up()
        {
            CreateTable("dbo.Posts", c => new
            {
                Id = c.Int(nullable: false, identity: true),
                Title = c.String(nullable: false, maxLength: 100),
                Body = c.String(nullable: false, unicode: true, storeType: "nvarchar(max)"),
                Category = c.String(nullable: false, maxLength: 40),
                ImageUrl = c.String(maxLength: 500),
                Author = c.String(nullable: false, maxLength: 80),
                AuthorRole = c.String(maxLength: 300),
                AvatarUrl = c.String(maxLength: 500),
                Likes = c.Int(nullable: false),
                Comments = c.Int(nullable: false),
                CreatedAt = c.DateTime(nullable: false)
            }).PrimaryKey(t => t.Id);
            CreateIndex("dbo.Posts", "CreatedAt");
        }

        public override void Down()
        {
            DropIndex("dbo.Posts", new[] { "CreatedAt" });
            DropTable("dbo.Posts");
        }
    }
}
