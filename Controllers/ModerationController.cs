using System;
using System.Linq;
using System.Web.Mvc;
using GuildHal.Models;

namespace GuildHal.Controllers
{
    [AuditManagement]
    public class ModerationController : Controller
    {
        [HttpGet, RequireRole(AppRoles.Moderator, AppRoles.Admin)]
        public ActionResult Reports(int page = 1)
        {
            if (page < 1 || page > 10000) return new HttpStatusCodeResult(400);
            Response.Cache.SetNoStore();
            using (var db = new GuildHalContext())
            {
                var reports = db.AbuseReports.OrderByDescending(r => r.Id).Skip((page - 1) * 20).Take(21).Select(r => new
                {
                    r.Id, r.Reason, r.CommentId, r.CreatedAt,
                    PostId = r.PostId ?? db.CommunityComments.Where(c => c.Id == r.CommentId).Select(c => (int?)c.PostId).FirstOrDefault(),
                    Content = r.CommentId.HasValue
                        ? db.CommunityComments.Where(c => c.Id == r.CommentId).Select(c => c.Content).FirstOrDefault()
                        : db.Posts.Where(p => p.Id == r.PostId).Select(p => p.Title).FirstOrDefault(),
                    IsHidden = db.CommunityComments.Any(c => c.Id == r.CommentId && c.IsHidden)
                }).ToList();
                return Json(new { items = reports.Take(20), more = reports.Count > 20 }, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpGet, RequireRole(AppRoles.Moderator, AppRoles.Admin)]
        public ActionResult Members()
        {
            using (var db = new GuildHalContext())
                return Json(db.Users.OrderBy(u => u.DisplayName).Select(u => new { id = u.Id, name = u.DisplayName, role = u.Role, status = u.Status, bannedUntil = u.BannedUntil, mutedUntil = u.MutedUntil }).ToList(), JsonRequestBehavior.AllowGet);
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Moderator, AppRoles.Admin)]
        public ActionResult HideComment(int id, bool hidden = true)
        {
            using (var db = new GuildHalContext()) { var c = db.CommunityComments.SingleOrDefault(x => x.Id == id); if (c == null) return HttpNotFound(); if (c.IsHidden != hidden) { var post = db.Posts.SingleOrDefault(p => p.Id == c.PostId); if (post != null) post.Comments = Math.Max(0, post.Comments + (hidden ? -1 : 1)); c.IsHidden = hidden; } db.SaveChanges(); return Json(new { success = true }); }
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Moderator, AppRoles.Admin)]
        public ActionResult DeleteComment(int id)
        {
            using (var db = new GuildHalContext()) { var c = db.CommunityComments.SingleOrDefault(x => x.Id == id); if (c == null) return HttpNotFound(); if (!c.IsHidden) { var post = db.Posts.SingleOrDefault(p => p.Id == c.PostId); if (post != null) post.Comments = Math.Max(0, post.Comments - 1); } db.CommunityComments.Remove(c); db.SaveChanges(); return Json(new { success = true }); }
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Member, AppRoles.Moderator, AppRoles.Admin)]
        [RequireNotMuted]
        public ActionResult ReportComment(int id, string reason)
        {
            if (String.IsNullOrWhiteSpace(reason) || reason.Length > 1000) return new HttpStatusCodeResult(400, "Lý do báo cáo không hợp lệ.");
            int userId; if (!Int32.TryParse(AccessContext.UserId(HttpContext), out userId)) return new HttpStatusCodeResult(401);
            using (var db = new GuildHalContext()) { if (!db.CommunityComments.Any(x => x.Id == id && !x.IsHidden && db.Posts.Any(p => p.Id == x.PostId && p.Status == PostStates.Published))) return HttpNotFound(); db.AbuseReports.Add(new AbuseReport { CommentId = id, ReporterId = userId, Reason = reason.Trim(), CreatedAt = DateTime.UtcNow }); db.SaveChanges(); return Json(new { success = true }); }
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Moderator, AppRoles.Admin)]
        public ActionResult MuteMember(int id, int hours)
        {
            if (hours < 1 || hours > 720) return new HttpStatusCodeResult(400, "Thời hạn phải từ 1 đến 720 giờ.");
            using (var db = new GuildHalContext())
            {
                var user = db.Users.SingleOrDefault(x => x.Id == id);
                if (user == null) return HttpNotFound();
                if (user.Role != AppRoles.Member) return new HttpStatusCodeResult(403, "Moderator chỉ được hạn chế tài khoản Member.");
                user.MutedUntil = DateTime.UtcNow.AddHours(hours); db.SaveChanges(); return Json(new { success = true, until = user.MutedUntil });
            }
        }
    }
}
