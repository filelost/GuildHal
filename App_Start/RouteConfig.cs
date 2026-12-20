using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace GuildHal
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");
            routes.MapRoute("Robots", "robots.txt", new { controller = "Home", action = "Robots" });
            routes.MapRoute("Sitemap", "sitemap.xml", new { controller = "Home", action = "Sitemap" });
            routes.MapRoute("Article", "bai-viet/{id}", new { controller = "Home", action = "Article" }, new { id = @"\d+" });
            routes.MapRoute("Profile", "thanh-vien/{id}", new { controller = "Home", action = "ProfilePage" }, new { id = @"\d+" });

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
            );
        }
    }
}
    
