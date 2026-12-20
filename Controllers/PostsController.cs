using System;
using System.Data.SqlClient;
using System.Linq;
using System.IO;
using System.Web;
using System.Web.Mvc;
using GuildHal.Models;

namespace GuildHal.Controllers
{
    public class PostsController : Controller
    {
        private const string UploadPrefix = "upload:";

        [HttpGet]
        public ActionResult Media(string name)
        {
            if (name == null || !System.Text.RegularExpressions.Regex.IsMatch(name, @"\A[a-f0-9]{32}\.(jpg|png|mp4)\z")) return HttpNotFound();
            var userId = ParseUserId();
            var moderator = userId.HasValue && AccessContext.IsModerator(AccessContext.Role(HttpContext));
            using (var db = new GuildHalContext())
                if (!db.Posts.Any(p => p.ImageUrl == UploadPrefix + name && (p.Status == PostStates.Published ||
                    (userId.HasValue && p.AuthorId == userId) || (moderator && (p.Status == PostStates.Pending || p.Status == PostStates.Hidden)))))
                    return HttpNotFound();
            var path = Path.Combine(Server.MapPath("~/App_Data/PostMedia"), name);
            if (!System.IO.File.Exists(path)) return HttpNotFound();
            Response.Cache.SetNoStore();
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(path, name.EndsWith(".mp4") ? "video/mp4" : name.EndsWith(".png") ? "image/png" : "image/jpeg");
        }

        public static bool IsUploadedMedia(string value) { return value != null && value.StartsWith(UploadPrefix, StringComparison.Ordinal); }

        [HttpGet]
        public ActionResult Index(string category = null, string search = null, string scope = "common", string sort = "recent", int page = 1)
        {
            Response.Cache.SetCacheability(System.Web.HttpCacheability.Private);
            Response.Cache.SetNoStore();
            try
            {
                using (var db = new GuildHalContext())
                {
                    var userId = ParseUserId();
                    var role = userId.HasValue ? AccessContext.Role(HttpContext) : AppRoles.Guest;
                    if (page < 1 || page > 10000) return new HttpStatusCodeResult(400);
                    var query = db.Posts.AsQueryable();
                    if (scope == "mine") query = query.Where(p => userId.HasValue && p.AuthorId == userId && p.Status != PostStates.Hidden);
                    else if (scope == "saved") query = query.Where(p => p.Status == PostStates.Published && userId.HasValue && db.Bookmarks.Any(b => b.UserId == userId && b.PostId == p.Id));
                    else if (AccessContext.IsModerator(role)) query = query.Where(p => p.Status == PostStates.Published || p.Status == PostStates.Pending || p.Status == PostStates.Hidden);
                    else query = query.Where(p => p.Status == PostStates.Published);
                    if (!String.IsNullOrWhiteSpace(category)) query = query.Where(p => p.Category == category);
                    if (!String.IsNullOrWhiteSpace(search)) { search = search.Trim(); if (search.Length > 100) search = search.Substring(0, 100); query = query.Where(p => p.Title.Contains(search) || p.Body.Contains(search) || p.Author.Contains(search) || p.Category.Contains(search)); }
                    var ordered = sort == "popular" ? query.OrderByDescending(p => p.Likes).ThenByDescending(p => p.Id) : query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id);
                    var rows = ordered.Skip((page - 1) * 20).Take(21).ToList();
                    Response.Headers["X-Has-More"] = rows.Count > 20 ? "true" : "false";
                    rows = rows.Take(20).ToList();
                    var ids = rows.Select(p => p.Id).ToList();
                    var reactions = userId.HasValue ? db.PostReactions.Where(x => x.UserId == userId.Value && ids.Contains(x.PostId)).ToList() : new System.Collections.Generic.List<PostReaction>();
                    var savedIds = userId.HasValue ? db.Bookmarks.Where(x => x.UserId == userId.Value && ids.Contains(x.PostId)).Select(x => x.PostId).ToList() : new System.Collections.Generic.List<int>();
                    var visible = rows.Select(p => new
                    {
                        id = "db-" + p.Id, authorId = p.AuthorId, author = p.Author, role = p.AuthorRole + " · " + p.TimeLabel,
                        avatar = p.AvatarUrl, category = p.Category, categoryId = p.CategoryId, title = p.Title,
                        body = p.Body,
                        excerpt = p.Body.Length > 260 ? p.Body.Substring(0, 260) + "…" : p.Body,
                        image = IsUploadedMedia(p.ImageUrl) ? Url.Action("Media", "Posts", new { name = p.ImageUrl.Substring(UploadPrefix.Length) }) : p.ImageUrl,
                        isVideo = IsUploadedMedia(p.ImageUrl) && p.ImageUrl.EndsWith(".mp4"),
                        likes = p.Likes, comments = p.Comments,
                        time = p.Status == PostStates.Published ? "Bài viết cộng đồng" : p.Status, featured = p.IsFeatured,
                        mine = userId.HasValue && p.AuthorId == userId.Value,
                        liked = reactions.Any(x => x.PostId == p.Id), reaction = reactions.Where(x => x.PostId == p.Id).Select(x => x.ReactionType).FirstOrDefault(), saved = savedIds.Contains(p.Id),
                        status = p.Status, canEdit = userId.HasValue && p.AuthorId == userId.Value,
                        canModerate = AccessContext.IsModerator(role), rejectReason = p.RejectReason
                    });
                    return Json(visible.ToList(), JsonRequestBehavior.AllowGet);
                }
            }
            catch (SqlException) { return new HttpStatusCodeResult(503, "Không thể truy cập cơ sở dữ liệu."); }
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Member, AppRoles.Moderator, AppRoles.Admin)]
        [RequireNotMuted]
        public ActionResult Create(string title, string body, int categoryId, string image, string action = "submit", int? id = null, HttpPostedFileBase mediaFile = null)
        {
            if (String.IsNullOrWhiteSpace(title) || String.IsNullOrWhiteSpace(body)) return new HttpStatusCodeResult(400, "Vui lòng nhập tiêu đề và nội dung.");
            if (title.Length > 100 || body.Length > 5000) return new HttpStatusCodeResult(400, "Tiêu đề tối đa 100 ký tự, nội dung tối đa 5000 ký tự.");
            int userId; if (!Int32.TryParse(AccessContext.UserId(HttpContext), out userId)) return new HttpStatusCodeResult(401);
            try
            {
                using (var db = new GuildHalContext())
                {
                    var user = db.Users.SingleOrDefault(u => u.Id == userId && u.Status == AccountStates.Active);
                    if (user == null) return new HttpStatusCodeResult(403, "Tài khoản không hoạt động.");
                    var selectedCategory = db.Categories.SingleOrDefault(c => c.Id == categoryId);
                    if (selectedCategory == null) return new HttpStatusCodeResult(400, "Danh mục game không hợp lệ.");
                    var post = id.HasValue ? db.Posts.SingleOrDefault(p => p.Id == id.Value) : null;
                    if (id.HasValue && post == null) return HttpNotFound();
                    if (post != null && post.AuthorId != userId) return new HttpStatusCodeResult(403, "Chỉ tác giả mới được sửa bài viết này.");
                    var wasPublished = post != null && post.Status == PostStates.Published;
                    if (post == null)
                    {
                        post = new Post { AuthorId = user.Id, Author = user.DisplayName, AuthorRole = "Thành viên", AvatarUrl = user.AvatarUrl, CreatedAt = DateTime.UtcNow };
                        db.Posts.Add(post);
                    }
                    post.Title = title.Trim(); post.Body = body.Trim(); post.Category = selectedCategory.GameName;
                    post.CategoryId = selectedCategory.Id;
                    var oldMedia = post.ImageUrl;
                    string uploadedPath = null;
                    if (mediaFile != null && mediaFile.ContentLength > 0)
                    {
                        var extension = GetMediaExtension(mediaFile);
                        if (extension == null)
                        {
                            Response.StatusCode = 400;
                            Response.TrySkipIisCustomErrors = true;
                            return Content("Chọn ảnh JPEG, PNG hoặc video MP4 hợp lệ, tối đa 10 MB.", "text/plain", System.Text.Encoding.UTF8);
                        }
                        var directory = Server.MapPath("~/App_Data/PostMedia");
                        Directory.CreateDirectory(directory);
                        var name = Guid.NewGuid().ToString("N") + extension;
                        uploadedPath = Path.Combine(directory, name);
                        post.ImageUrl = UploadPrefix + name;
                    }
                    else if (!String.IsNullOrWhiteSpace(image))
                    {
                        Uri legacyUrl;
                        if (image.Length > 500 || !Uri.TryCreate(image.Trim(), UriKind.Absolute, out legacyUrl) ||
                            (legacyUrl.Scheme != Uri.UriSchemeHttp && legacyUrl.Scheme != Uri.UriSchemeHttps))
                            return new HttpStatusCodeResult(400);
                        post.ImageUrl = image.Trim();
                    }
                    post.UpdatedAt = DateTime.UtcNow;
                    post.Status = action == "draft" ? PostStates.Draft : PostStates.Pending;
                    if (wasPublished) { post.Status = PostStates.Pending; post.ApprovedBy = null; }
                    post.RejectReason = null;
                    try
                    {
                        if (uploadedPath != null) mediaFile.SaveAs(uploadedPath);
                        db.SaveChanges();
                    }
                    catch
                    {
                        if (uploadedPath != null) DeleteMediaFile(uploadedPath);
                        throw;
                    }
                    if (oldMedia != post.ImageUrl) RemoveUploadedMedia(oldMedia);
                    return Json(new { success = true, id = post.Id, status = post.Status });
                }
            }
            catch (SqlException) { return new HttpStatusCodeResult(503, "Không thể lưu vào cơ sở dữ liệu."); }
        }

        private static string GetMediaExtension(HttpPostedFileBase file)
        {
            if (file.ContentLength < 12 || file.ContentLength > 10 * 1024 * 1024 || !file.InputStream.CanSeek) return null;
            var header = new byte[12];
            try
            {
                var offset = 0;
                while (offset < header.Length)
                {
                    var read = file.InputStream.Read(header, offset, header.Length - offset);
                    if (read == 0) return null;
                    offset += read;
                }
            }
            finally { file.InputStream.Position = 0; }
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if ((extension == ".jpg" || extension == ".jpeg") && header[0] == 255 && header[1] == 216 && header[2] == 255) return ".jpg";
            if (extension == ".png" && header.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return ".png";
            if (extension == ".mp4" && System.Text.Encoding.ASCII.GetString(header, 4, 4) == "ftyp") return ".mp4";
            return null;
        }

        private void RemoveUploadedMedia(string value)
        {
            if (!IsUploadedMedia(value)) return;
            var name = value.Substring(UploadPrefix.Length);
            if (System.Text.RegularExpressions.Regex.IsMatch(name, @"\A[a-f0-9]{32}\.(jpg|png|mp4)\z"))
                DeleteMediaFile(Path.Combine(Server.MapPath("~/App_Data/PostMedia"), name));
        }

        private static void DeleteMediaFile(string path)
        {
            try { System.IO.File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Moderator, AppRoles.Admin)]
        [AuditManagement]
        public ActionResult Review(int id, string decision, string rejectReason)
        {
            if (decision == "reject" && (String.IsNullOrWhiteSpace(rejectReason) || rejectReason.Trim().Length > 1000))
                return new HttpStatusCodeResult(400, "Lý do từ chối phải từ 1 đến 1000 ký tự.");
            using (var db = new GuildHalContext())
            {
                var post = db.Posts.SingleOrDefault(p => p.Id == id);
                if (post == null) return HttpNotFound();
                if (post.Status != PostStates.Pending) return new HttpStatusCodeResult(409, "Chỉ bài đang chờ duyệt mới có thể xét duyệt.");
                if (decision == "approve") { post.Status = PostStates.Published; post.ApprovedBy = ParseUserId(); }
                else if (decision == "reject" && !String.IsNullOrWhiteSpace(rejectReason)) { post.Status = PostStates.Rejected; post.RejectReason = rejectReason.Trim(); }
                else return new HttpStatusCodeResult(400, "Chọn duyệt hoặc nhập lý do từ chối.");
                post.UpdatedAt = DateTime.UtcNow; db.SaveChanges(); return Json(new { success = true, status = post.Status });
            }
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Member, AppRoles.Moderator, AppRoles.Admin)]
        public ActionResult Delete(int id)
        {
            int userId; if (!Int32.TryParse(AccessContext.UserId(HttpContext), out userId)) return new HttpStatusCodeResult(401);
            using (var db = new GuildHalContext())
            {
                var post = db.Posts.SingleOrDefault(p => p.Id == id); if (post == null) return HttpNotFound();
                if (post.AuthorId != userId && !AccessContext.IsModerator(AccessContext.Role(HttpContext))) return new HttpStatusCodeResult(403, "Chỉ được xóa bài của bạn.");
                db.Posts.Remove(post); db.SaveChanges(); RemoveUploadedMedia(post.ImageUrl); return Json(new { success = true });
            }
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Moderator, AppRoles.Admin)]
        [AuditManagement]
        public ActionResult Feature(int id, bool featured = true)
        {
            using (var db = new GuildHalContext()) { var p = db.Posts.SingleOrDefault(x => x.Id == id); if (p == null) return HttpNotFound(); p.IsFeatured = featured; db.SaveChanges(); return Json(new { success = true }); }
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Moderator, AppRoles.Admin)]
        [AuditManagement]
        public ActionResult Hide(int id, bool hidden = true)
        {
            using (var db = new GuildHalContext())
            {
                var p = db.Posts.SingleOrDefault(x => x.Id == id); if (p == null) return HttpNotFound();
                if (hidden && p.Status != PostStates.Published) return new HttpStatusCodeResult(409, "Chỉ bài đã xuất bản mới có thể ẩn.");
                if (!hidden && p.Status != PostStates.Hidden) return new HttpStatusCodeResult(409, "Bài viết này không ở trạng thái ẩn.");
                p.Status = hidden ? PostStates.Hidden : PostStates.Published; p.UpdatedAt = DateTime.UtcNow; db.SaveChanges(); return Json(new { success = true, status = p.Status });
            }
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Member, AppRoles.Moderator, AppRoles.Admin)]
        [RequireNotMuted]
        public ActionResult React(int id, string reaction = "Like")
        {
            int userId; if (!Int32.TryParse(AccessContext.UserId(HttpContext), out userId)) return new HttpStatusCodeResult(401);
            var allowedReactions = new[] { "Like", "Love", "Haha", "Wow", "Sad", "Angry" };
            if (!allowedReactions.Contains(reaction)) return new HttpStatusCodeResult(400, "Biểu tượng cảm xúc không hợp lệ.");
            using (var db = new GuildHalContext())
            {
                var post = db.Posts.SingleOrDefault(p => p.Id == id && p.Status == PostStates.Published);
                if (post == null) return HttpNotFound();
                var existing = db.PostReactions.SingleOrDefault(x => x.PostId == id && x.UserId == userId);
                if (existing == null) { db.PostReactions.Add(new PostReaction { PostId = id, UserId = userId, ReactionType = reaction, CreatedAt = DateTime.UtcNow }); post.Likes++; }
                else if (existing.ReactionType == reaction) { db.PostReactions.Remove(existing); post.Likes = Math.Max(0, post.Likes - 1); reaction = null; }
                else existing.ReactionType = reaction;
                db.SaveChanges(); return Json(new { success = true, liked = reaction != null, reaction = reaction, likes = post.Likes });
            }
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Member, AppRoles.Moderator, AppRoles.Admin)]
        public ActionResult Bookmark(int id)
        {
            int userId; if (!Int32.TryParse(AccessContext.UserId(HttpContext), out userId)) return new HttpStatusCodeResult(401);
            using (var db = new GuildHalContext())
            {
                if (!db.Posts.Any(p => p.Id == id && p.Status == PostStates.Published)) return HttpNotFound();
                var saved = db.Bookmarks.SingleOrDefault(x => x.PostId == id && x.UserId == userId);
                if (saved == null) db.Bookmarks.Add(new GuildHal.Models.Bookmark { PostId = id, UserId = userId, CreatedAt = DateTime.UtcNow }); else db.Bookmarks.Remove(saved);
                db.SaveChanges(); return Json(new { success = true, saved = saved == null });
            }
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Member, AppRoles.Moderator, AppRoles.Admin)]
        [RequireNotMuted]
        public ActionResult Comment(int id, string content)
        {
            if (String.IsNullOrWhiteSpace(content) || content.Length > 2000) return new HttpStatusCodeResult(400, "Bình luận tối đa 2000 ký tự.");
            int userId; if (!Int32.TryParse(AccessContext.UserId(HttpContext), out userId)) return new HttpStatusCodeResult(401);
            using (var db = new GuildHalContext())
            {
                var post = db.Posts.SingleOrDefault(p => p.Id == id && p.Status == PostStates.Published); if (post == null) return HttpNotFound();
                var user = db.Users.SingleOrDefault(u => u.Id == userId && u.Status == AccountStates.Active); if (user == null) return new HttpStatusCodeResult(403);
                var comment = new GuildHal.Models.Comment { PostId = id, UserId = userId, Content = content.Trim(), CreatedAt = DateTime.UtcNow };
                db.CommunityComments.Add(comment); post.Comments++; db.SaveChanges();
                return Json(new { success = true, comments = post.Comments, comment = new { id = comment.Id, userId, author = user.DisplayName, content = comment.Content, avatar = user.AvatarUrl ?? "https://i.pravatar.cc/80?u=" + user.Id, createdAt = comment.CreatedAt } });
            }
        }

        [HttpGet]
        public ActionResult GetComments(int id, int page = 1)
        {
            if (page < 1 || page > 10000) return new HttpStatusCodeResult(400);
            using (var db = new GuildHalContext())
            {
                if (!db.Posts.Any(p => p.Id == id && p.Status == PostStates.Published)) return HttpNotFound();
                var comments = (from c in db.CommunityComments
                                join u in db.Users on c.UserId equals u.Id
                                where c.PostId == id && !c.IsHidden
                                orderby c.CreatedAt
                                select new { id = c.Id, userId = c.UserId, author = u.DisplayName, content = c.Content, createdAt = c.CreatedAt, avatar = u.AvatarUrl })
                               .OrderBy(c => c.createdAt).ThenBy(c => c.id).Skip((page - 1) * 20).Take(21).ToList()
                               .Select(c => new { c.id, c.userId, c.author, c.content, avatar = c.avatar ?? "https://i.pravatar.cc/80?u=" + c.userId, createdAt = c.createdAt })
                               .ToList();
                Response.Headers["X-Has-More"] = comments.Count > 20 ? "true" : "false";
                return Json(comments.Take(20).ToList(), JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost, ValidateAntiForgeryToken, RequireRole(AppRoles.Member, AppRoles.Moderator, AppRoles.Admin)]
        [RequireNotMuted]
        public ActionResult Report(int id, string reason)
        {
            if (String.IsNullOrWhiteSpace(reason) || reason.Length > 1000) return new HttpStatusCodeResult(400, "Vui lòng nêu lý do báo cáo (tối đa 1000 ký tự).");
            int userId; if (!Int32.TryParse(AccessContext.UserId(HttpContext), out userId)) return new HttpStatusCodeResult(401);
            using (var db = new GuildHalContext())
            {
                if (!db.Posts.Any(p => p.Id == id && p.Status == PostStates.Published)) return HttpNotFound();
                db.AbuseReports.Add(new AbuseReport { PostId = id, ReporterId = userId, Reason = reason.Trim(), CreatedAt = DateTime.UtcNow });
                db.SaveChanges(); return Json(new { success = true, message = "Đã gửi báo cáo tới đội kiểm duyệt." });
            }
        }

        private int? ParseUserId() { int id; return Int32.TryParse(AccessContext.UserId(HttpContext), out id) ? (int?)id : null; }
    }
}
