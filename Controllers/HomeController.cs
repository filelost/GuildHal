using System;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Web.Mvc;
using System.Xml.Linq;
using GuildHal.Models;

namespace GuildHal.Controllers
{
    public class HomeController : Controller
    {
        private string PublicUrl(string path)
        {
            var configured = ConfigurationManager.AppSettings["PublicSiteUrl"];
            var origin = !String.IsNullOrWhiteSpace(configured) ? configured.TrimEnd('/') : Request.Url.GetLeftPart(UriPartial.Authority);
            return origin + Url.Content("~/").TrimEnd('/') + path;
        }
        public ActionResult Index()
        {
            ViewBag.CanonicalUrl = PublicUrl("/");
            ViewBag.PublicPosts = new Post[0];
            ViewBag.RecentMembers = new User[0];
            ViewBag.MemberCount = 0;
            try { using (var db = new GuildHalContext()) {
                ViewBag.PublicPosts = db.Posts.Where(p => p.Status == PostStates.Published).OrderByDescending(p => p.CreatedAt).Take(50).ToList();
                ViewBag.RecentMembers = db.Users.Where(u => u.Status == AccountStates.Active).OrderByDescending(u => u.CreatedAt).Take(6).ToList();
                ViewBag.MemberCount = db.Users.Count(u => u.Status == AccountStates.Active);
            } }
            catch (System.Data.SqlClient.SqlException) { }
            return View();
        }
        [HttpGet]
        public ActionResult Categories()
        {
            using (var db = new GuildHalContext())
                return Json(db.Categories.OrderBy(c => c.GameName).Select(c => new { c.Id, c.GameName, c.Slug, PostCount = db.Posts.Count(p => p.CategoryId == c.Id && p.Status == PostStates.Published) }).ToList(), JsonRequestBehavior.AllowGet);
        }
        public ActionResult Article(int id)
        {
            using (var db = new GuildHalContext())
            {
                var post = db.Posts.SingleOrDefault(p => p.Id == id && p.Status == PostStates.Published);
                if (post == null) return HttpNotFound();
                ViewBag.CanonicalUrl = PublicUrl("/bai-viet/" + post.Id);
                ViewBag.SeoTitle = post.Title + " | Guild Game Hub";
                var description = String.Join(" ", (post.Body ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
                ViewBag.SeoDescription = description.Length > 155 ? description.Substring(0, 152) + "..." : description;
                Uri image;
                if (Uri.TryCreate(post.ImageUrl, UriKind.Absolute, out image) && (image.Scheme == Uri.UriSchemeHttp || image.Scheme == Uri.UriSchemeHttps)) ViewBag.SeoImage = image.AbsoluteUri;
                ViewBag.OgType = "article";
                return View(post);
            }
        }
        public ActionResult ProfilePage(int id)
        {
            using (var db = new GuildHalContext())
            {
                var user = db.Users.SingleOrDefault(u => u.Id == id && u.Status == AccountStates.Active);
                if (user == null) return HttpNotFound();
                ViewBag.CanonicalUrl = PublicUrl("/thanh-vien/" + user.Id);
                ViewBag.SeoTitle = user.DisplayName + " | Guild Game Hub";
                ViewBag.SeoDescription = "Hồ sơ và bài viết cộng đồng của " + user.DisplayName + " trên Guild Game Hub.";
                ViewBag.IsOwner = AccessContext.UserId(HttpContext) == user.Id.ToString();
                ViewBag.PublicPosts = db.Posts.Where(p => p.AuthorId == user.Id && p.Status == PostStates.Published).OrderByDescending(p => p.CreatedAt).ToList();
                ViewBag.SavedPosts = ViewBag.IsOwner == true
                    ? (from bookmark in db.Bookmarks join post in db.Posts on bookmark.PostId equals post.Id
                       where bookmark.UserId == user.Id && post.Status == PostStates.Published
                       orderby bookmark.CreatedAt descending select post).ToList()
                    : new System.Collections.Generic.List<Post>();
                ViewBag.ReactionsReceived = (from reaction in db.PostReactions join post in db.Posts on reaction.PostId equals post.Id
                    where post.AuthorId == user.Id && post.Status == PostStates.Published select reaction.Id).Count();
                ViewBag.CommentsReceived = (from comment in db.CommunityComments join post in db.Posts on comment.PostId equals post.Id
                    where post.AuthorId == user.Id && post.Status == PostStates.Published && !comment.IsHidden select comment.Id).Count();
                Response.Cache.SetCacheability(System.Web.HttpCacheability.Private);
                Response.Cache.SetNoStore();
                return View("Profile", user);
            }
        }
        public ActionResult Robots() { return Content("User-agent: *\nAllow: /\nSitemap: " + PublicUrl("/sitemap.xml") + "\n", "text/plain", Encoding.UTF8); }
        public ActionResult Sitemap()
        {
            XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
            var root = new XElement(ns + "urlset", new XElement(ns + "url", new XElement(ns + "loc", PublicUrl("/"))));
            using (var db = new GuildHalContext())
                foreach (var post in db.Posts.Where(p => p.Status == PostStates.Published).Select(p => new { p.Id, p.UpdatedAt }).ToList())
                    root.Add(new XElement(ns + "url", new XElement(ns + "loc", PublicUrl("/bai-viet/" + post.Id)), new XElement(ns + "lastmod", post.UpdatedAt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ"))));
            return Content(new XDocument(new XDeclaration("1.0", "utf-8", null), root).ToString(), "application/xml", Encoding.UTF8);
        }
    }
}
