using System;
using System.Linq;
using System.Web.Mvc;
using GuildHal.Models;

namespace GuildHal.Controllers
{
    [RequireRole(AppRoles.Admin), AuditManagement]
    public class AdminController : Controller
    {
        [HttpGet]
        public ActionResult Categories()
        {
            using (var db = new GuildHalContext()) return Json(db.Categories.OrderBy(x => x.GameName).ToList(), JsonRequestBehavior.AllowGet);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SaveCategory(int? id, string gameName, string slug)
        {
            if (String.IsNullOrWhiteSpace(gameName) || String.IsNullOrWhiteSpace(slug) || gameName.Trim().Length > 40 || slug.Trim().Length > 100) return new HttpStatusCodeResult(400, "Tên game tối đa 40 ký tự và slug tối đa 100 ký tự.");
            using (var db = new GuildHalContext())
            using (var transaction = db.Database.BeginTransaction())
            {
                var c = id.HasValue ? db.Categories.SingleOrDefault(x => x.Id == id.Value) : null;
                if (id.HasValue && c == null) return HttpNotFound();
                if (c == null) { c = new Category(); db.Categories.Add(c); }
                var name = gameName.Trim(); var normalizedSlug = slug.Trim().ToLowerInvariant();
                if (db.Categories.Any(x => x.Id != c.Id && (x.GameName == name || x.Slug == normalizedSlug))) return new HttpStatusCodeResult(409, "Tên game hoặc slug đã tồn tại.");
                if (id.HasValue) foreach (var post in db.Posts.Where(p => p.CategoryId == c.Id)) post.Category = name;
                c.GameName = name; c.Slug = normalizedSlug;
                db.SaveChanges();
                AuditCategory(db, id.HasValue ? "UpdateCategory" : "CreateCategory", c.Id);
                transaction.Commit();
                return Json(new { success = true, id = c.Id });
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DeleteCategory(int id)
        {
            using (var db = new GuildHalContext())
            using (var transaction = db.Database.BeginTransaction())
            {
                var c = db.Categories.SingleOrDefault(x => x.Id == id); if (c == null) return HttpNotFound();
                if (db.Posts.Any(p => p.CategoryId == c.Id)) return new HttpStatusCodeResult(409, "Không thể xóa game đang có bài viết.");
                db.Categories.Remove(c);
                db.SaveChanges();
                AuditCategory(db, "DeleteCategory", id);
                transaction.Commit();
                return Json(new { success = true });
            }
        }

        private void AuditCategory(GuildHalContext db, string action, int categoryId)
        {
            var actorId = Int32.Parse(AccessContext.UserId(HttpContext));
            db.Database.ExecuteSqlCommand("INSERT INTO dbo.SecurityAudit(ActorId, Action, Target) VALUES (@p0,@p1,@p2)",
                actorId, "Admin/" + action, categoryId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        [HttpGet]
        public ActionResult Tags() { using (var db = new GuildHalContext()) return Json(db.Tags.OrderBy(x => x.Name).ToList(), JsonRequestBehavior.AllowGet); }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SaveTag(int? id, string name, string slug)
        {
            if (String.IsNullOrWhiteSpace(name) || String.IsNullOrWhiteSpace(slug)) return new HttpStatusCodeResult(400, "Tên tag và slug là bắt buộc.");
            using (var db = new GuildHalContext()) { var t = id.HasValue ? db.Tags.SingleOrDefault(x => x.Id == id.Value) : null; if (id.HasValue && t == null) return HttpNotFound(); if (t == null) { t = new Tag(); db.Tags.Add(t); } t.Name = name.Trim(); t.Slug = slug.Trim().ToLowerInvariant(); db.SaveChanges(); return Json(new { success = true, id = t.Id }); }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DeleteTag(int id) { using (var db = new GuildHalContext()) { var t = db.Tags.SingleOrDefault(x => x.Id == id); if (t == null) return HttpNotFound(); db.Tags.Remove(t); db.SaveChanges(); return Json(new { success = true }); } }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SetRole(int id, string role)
        {
            if (role != AppRoles.Member && role != AppRoles.Moderator) return new HttpStatusCodeResult(400, "Admin chỉ có thể gán Member hoặc Moderator.");
            using (var db = new GuildHalContext()) { var u = db.Users.SingleOrDefault(x => x.Id == id); var r = db.Roles.SingleOrDefault(x => x.Name == role); if (u == null || r == null) return HttpNotFound(); if (u.Role == AppRoles.Admin) return new HttpStatusCodeResult(403, "Không thể thay đổi vai trò Admin."); u.Role = role; u.RoleId = r.Id; db.SaveChanges(); return Json(new { success = true }); }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Ban(int id)
        {
            using (var db = new GuildHalContext()) { var u = db.Users.SingleOrDefault(x => x.Id == id); if (u == null) return HttpNotFound(); if (u.Id.ToString() == AccessContext.UserId(HttpContext)) return new HttpStatusCodeResult(403, "Không thể tự khóa tài khoản của mình."); u.Status = AccountStates.Banned; u.BannedUntil = null; db.SaveChanges(); return Json(new { success = true }); }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Unban(int id)
        {
            using (var db = new GuildHalContext()) { var u = db.Users.SingleOrDefault(x => x.Id == id); if (u == null) return HttpNotFound(); u.Status = AccountStates.Active; u.BannedUntil = null; db.SaveChanges(); return Json(new { success = true }); }
        }
    }
}
