using System;
using System.Linq;
using System.Security.Cryptography;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using System.Configuration;
using System.Net.Mail;
using GuildHal.Models;

namespace GuildHal.Controllers
{
    public class AccountController : Controller
    {
        private const int Iterations = 120000;

        [HttpGet]
        public ActionResult Status()
        {
            var userId = AccessContext.UserId(HttpContext);
            if (User.Identity.IsAuthenticated && userId != null)
            {
                using (var db = new GuildHalContext())
                {
                    int id;
                    var user = Int32.TryParse(userId, out id) ? db.Users.SingleOrDefault(u => u.Id == id) : null;
                    if (user != null && user.Status == AccountStates.Active)
                    {
                        Session["GuildHal.Role"] = user.Role;
                        Session["GuildHal.DisplayName"] = user.DisplayName;
                        return Json(new { authenticated = true, name = user.Email, displayName = user.DisplayName, role = user.Role, userId = user.Id, avatar = user.AvatarUrl }, JsonRequestBehavior.AllowGet);
                    }
                }
            }
            if (User.Identity.IsAuthenticated) FormsAuthentication.SignOut();
            return Json(new { authenticated = false, role = AppRoles.Guest }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Register(string name, string email, string password)
        {
            name = (name ?? "").Trim();
            email = (email ?? "").Trim().ToLowerInvariant();
            if (name.Length < 2 || name.Length > 80 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email) ||
                String.IsNullOrEmpty(password) || password.Length < 8 || password.Length > 200)
                return new HttpStatusCodeResult(400, "Vui lòng nhập tên hợp lệ, email đúng định dạng và mật khẩu từ 8 ký tự.");

            using (var db = new GuildHalContext())
            {
                if (db.Users.Any(u => u.Email == email))
                    return new HttpStatusCodeResult(409, "Email này đã được đăng ký.");

                var salt = new byte[32];
                using (var generator = RandomNumberGenerator.Create()) generator.GetBytes(salt);
                var user = new User
                {
                    DisplayName = name, Email = email,
                    PasswordSalt = Convert.ToBase64String(salt),
                    PasswordHash = HashPassword(password, salt), CreatedAt = DateTime.UtcNow,
                    Role = AppRoles.Member, RoleId = db.Roles.Where(r => r.Name == AppRoles.Member).Select(r => r.Id).FirstOrDefault(), Status = AccountStates.Active
                };
                db.Users.Add(user);
                db.SaveChanges();
                FormsAuthentication.SetAuthCookie(email, false);
                Session["GuildHal.DisplayName"] = user.DisplayName;
                Session["GuildHal.UserId"] = user.Id.ToString();
                Session["GuildHal.Role"] = user.Role;
                return Json(new { success = true, id = user.Id, role = user.Role, name = user.DisplayName, email = user.Email });
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Login(string email, string password, bool remember = false)
        {
            email = (email ?? "").Trim().ToLowerInvariant();
            if (String.IsNullOrEmpty(email) || String.IsNullOrEmpty(password))
                return new HttpStatusCodeResult(400, "Vui lòng nhập email và mật khẩu.");

            using (var db = new GuildHalContext())
            {
                var clientKey = LoginKey(Request.UserHostAddress ?? "unknown");
                var emailKey = LoginKey(email);
                var cutoff = DateTime.UtcNow.AddMinutes(-15);
                db.Database.ExecuteSqlCommand("DELETE FROM dbo.LoginAttempts WHERE CreatedAt < @p0", DateTime.UtcNow.AddDays(-1));
                var attempts = db.Database.SqlQuery<int>("SELECT COUNT(*) FROM dbo.LoginAttempts WHERE CreatedAt >= @p0 AND (IdentityKey = @p1 OR IdentityKey = @p2)", cutoff, clientKey, emailKey).Single();
                if (attempts >= 20) return new HttpStatusCodeResult(429, "Có quá nhiều lần đăng nhập thất bại. Vui lòng thử lại sau 15 phút.");
                var user = db.Users.SingleOrDefault(u => u.Email == email);
                if (user == null || !VerifyPassword(password, user.PasswordSalt, user.PasswordHash))
                {
                    db.Database.ExecuteSqlCommand("INSERT INTO dbo.LoginAttempts(IdentityKey) VALUES (@p0), (@p1)", clientKey, emailKey);
                    return new HttpStatusCodeResult(401, "Email hoặc mật khẩu chưa chính xác.");
                }
                db.Database.ExecuteSqlCommand("DELETE FROM dbo.LoginAttempts WHERE IdentityKey = @p0", emailKey);
                if (user.Status == AccountStates.Banned && user.BannedUntil.HasValue && user.BannedUntil.Value <= DateTime.UtcNow)
                { user.Status = AccountStates.Active; user.BannedUntil = null; db.SaveChanges(); }
                if (user.Status == AccountStates.Banned)
                {
                    Response.StatusCode = 403;
                    Response.TrySkipIisCustomErrors = true;
                    return Content("Tài khoản đang bị khóa.", "text/plain", System.Text.Encoding.UTF8);
                }

                FormsAuthentication.SetAuthCookie(user.Email, remember);
                Session["GuildHal.DisplayName"] = user.DisplayName;
                Session["GuildHal.UserId"] = user.Id.ToString();
                Session["GuildHal.Role"] = user.Role;
                return Json(new { success = true, id = user.Id, role = user.Role, name = user.DisplayName, email = user.Email });
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        [RequireRole(AppRoles.Member, AppRoles.Moderator, AppRoles.Admin)]
        public ActionResult UpdateProfile(string displayName, HttpPostedFileBase avatarFile, HttpPostedFileBase coverFile, string bio)
        {
            int id;
            if (!Int32.TryParse(AccessContext.UserId(HttpContext), out id)) return new HttpStatusCodeResult(401);
            displayName = (displayName ?? "").Trim();
            bio = (bio ?? "").Trim();
            if (displayName.Length < 2 || displayName.Length > 80 || bio.Length > 300)
            {
                TempData["ProfileError"] = "Tên cần từ 2 đến 80 ký tự và tiểu sử tối đa 300 ký tự.";
                return RedirectToRoute("Profile", new { id = id });
            }
            byte[] avatarBytes, coverBytes;
            try { avatarBytes = ProcessProfileImage(avatarFile); coverBytes = ProcessProfileImage(coverFile); }
            catch (InvalidDataException ex) { TempData["ProfileError"] = ex.Message; return RedirectToRoute("Profile", new { id = id }); }
            var createdFiles = new System.Collections.Generic.List<string>();
            string oldAvatar = null, oldCover = null;
            try
            {
                using (var db = new GuildHalContext())
                {
                    var user = db.Users.SingleOrDefault(u => u.Id == id && u.Status == AccountStates.Active);
                    if (user == null) return new HttpStatusCodeResult(403);
                    user.DisplayName = displayName;
                    if (avatarBytes != null) oldAvatar = user.AvatarUrl;
                    if (coverBytes != null) oldCover = user.CoverUrl;
                    if (avatarBytes != null) user.AvatarUrl = SaveProfileImage(avatarBytes, createdFiles);
                    if (coverBytes != null) user.CoverUrl = SaveProfileImage(coverBytes, createdFiles);
                    user.Bio = String.IsNullOrEmpty(bio) ? null : bio;
                    foreach (var post in db.Posts.Where(p => p.AuthorId == id)) { post.Author = displayName; post.AvatarUrl = user.AvatarUrl; }
                    db.SaveChanges();
                    Session["GuildHal.DisplayName"] = displayName;
                }
            }
            catch { foreach (var path in createdFiles) { try { System.IO.File.Delete(path); } catch (IOException) { } } throw; }
            DeleteUnusedProfileImage(oldAvatar);
            DeleteUnusedProfileImage(oldCover);
            TempData["ProfileSuccess"] = "Đã cập nhật hồ sơ.";
            return RedirectToRoute("Profile", new { id = id });
        }

        private void DeleteUnusedProfileImage(string url)
        {
            if (String.IsNullOrWhiteSpace(url)) return;
            var prefix = Url.Content("~/Content/ProfileImages/");
            if (!url.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return;
            var name = url.Substring(prefix.Length);
            if (!System.Text.RegularExpressions.Regex.IsMatch(name, "^[a-fA-F0-9]{32}\\.png$")) return;
            using (var db = new GuildHalContext())
                if (db.Users.Any(u => u.AvatarUrl == url || u.CoverUrl == url)) return;
            try { System.IO.File.Delete(Path.Combine(Server.MapPath("~/Content/ProfileImages"), name)); }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        private string SaveProfileImage(byte[] bytes, System.Collections.Generic.List<string> createdFiles)
        {
            var directory = Server.MapPath("~/Content/ProfileImages");
            Directory.CreateDirectory(directory);
            var name = Guid.NewGuid().ToString("N") + ".png";
            var path = Path.Combine(directory, name);
            createdFiles.Add(path);
            System.IO.File.WriteAllBytes(path, bytes);
            return Url.Content("~/Content/ProfileImages/" + name);
        }

        private static byte[] ProcessProfileImage(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0) return null;
            if (file.ContentLength > 5 * 1024 * 1024) throw new InvalidDataException("Mỗi ảnh phải nhỏ hơn hoặc bằng 5 MB.");
            try
            {
                using (var source = Image.FromStream(file.InputStream, true, true))
                {
                    if (!source.RawFormat.Equals(ImageFormat.Jpeg) && !source.RawFormat.Equals(ImageFormat.Png))
                        throw new InvalidDataException("Vui lòng chọn ảnh JPEG hoặc PNG.");
                    if (source.Width < 1 || source.Height < 1 || (long)source.Width * source.Height > 20000000)
                        throw new InvalidDataException("Kích thước ảnh quá lớn (tối đa 20 triệu điểm ảnh).");
                    var scale = Math.Min(1.0, 2048.0 / Math.Max(source.Width, source.Height));
                    var width = Math.Max(1, (int)Math.Round(source.Width * scale));
                    var height = Math.Max(1, (int)Math.Round(source.Height * scale));
                    using (var bitmap = new Bitmap(width, height))
                    using (var graphics = Graphics.FromImage(bitmap))
                    using (var output = new MemoryStream())
                    {
                        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        graphics.DrawImage(source, 0, 0, width, height);
                        bitmap.Save(output, ImageFormat.Png);
                        return output.ToArray();
                    }
                }
            }
            catch (ArgumentException) { throw new InvalidDataException("Không đọc được ảnh. Vui lòng chọn tệp JPEG hoặc PNG hợp lệ."); }
            catch (OutOfMemoryException) { throw new InvalidDataException("Không đọc được ảnh. Vui lòng chọn tệp JPEG hoặc PNG hợp lệ."); }
            catch (System.Runtime.InteropServices.ExternalException) { throw new InvalidDataException("Không đọc được ảnh. Vui lòng chọn tệp JPEG hoặc PNG hợp lệ."); }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Remove("GuildHal.DisplayName");
            Session.Remove("GuildHal.UserId");
            Session.Remove("GuildHal.Role");
            return Json(new { success = true });
        }

        [HttpGet]
        public ActionResult ForgotPassword() { ViewBag.HideAppScript = true; return View(); }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ForgotPassword(string email)
        {
            ViewBag.HideAppScript = true;
            var origin = ConfigurationManager.AppSettings["PublicSiteUrl"];
            var sender = ConfigurationManager.AppSettings["ResetMailFrom"];
            Uri publicUri;
            if (String.IsNullOrWhiteSpace(sender) || !Uri.TryCreate(origin, UriKind.Absolute, out publicUri) || publicUri.Scheme != Uri.UriSchemeHttps)
            { ViewBag.Error = "Chức năng chưa được cấu hình email và địa chỉ HTTPS. Vui lòng liên hệ quản trị viên."; return View(); }
            email = (email ?? "").Trim().ToLowerInvariant();
            using (var db = new GuildHalContext())
            {
                var key = LoginKey("reset:" + (Request.UserHostAddress ?? "unknown"));
                var cutoff = DateTime.UtcNow.AddMinutes(-15);
                if (db.Database.SqlQuery<int>("SELECT COUNT(*) FROM dbo.LoginAttempts WHERE IdentityKey=@p0 AND CreatedAt >= @p1", key, cutoff).Single() >= 5)
                { ViewBag.Error = "Bạn đã gửi quá nhiều yêu cầu. Vui lòng thử lại sau 15 phút."; return View(); }
                db.Database.ExecuteSqlCommand("INSERT INTO dbo.LoginAttempts(IdentityKey) VALUES (@p0)", key);
                var user = db.Users.SingleOrDefault(u => u.Email == email && u.Status == AccountStates.Active);
                if (user != null)
                {
                    var bytes = new byte[32]; using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
                    var token = Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
                    db.Database.ExecuteSqlCommand("DELETE FROM dbo.PasswordResetTokens WHERE UserId=@p0 OR ExpiresAt < @p1", user.Id, DateTime.UtcNow);
                    db.Database.ExecuteSqlCommand("INSERT INTO dbo.PasswordResetTokens(TokenHash, UserId, ExpiresAt) VALUES (@p0,@p1,@p2)", LoginKey(token), user.Id, DateTime.UtcNow.AddMinutes(30));
                    var link = origin.TrimEnd('/') + Url.Action("ResetPassword", "Account", new { token = token });
                    try { using (var message = new MailMessage(sender, user.Email, "Đặt lại mật khẩu Guild Game Hub", "Truy cập liên kết sau trong vòng 30 phút để đặt lại mật khẩu: " + link)) using (var smtp = new SmtpClient()) smtp.Send(message); }
                    catch (Exception ex) { System.Diagnostics.Trace.TraceError("Password reset mail failed: " + ex.GetType().Name); }
                }
            }
            ViewBag.Message = "Nếu email tồn tại, hướng dẫn đặt lại mật khẩu sẽ được gửi đến hộp thư của bạn.";
            return View();
        }

        [HttpGet]
        public ActionResult ResetPassword(string token) { Response.Headers["Referrer-Policy"] = "no-referrer"; Response.Cache.SetNoStore(); ViewBag.HideAppScript = true; ViewBag.Token = token; return View(); }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ResetPassword(string token, string password, string confirmation)
        {
            ViewBag.HideAppScript = true; ViewBag.Token = token;
            if (String.IsNullOrWhiteSpace(token) || token.Length > 100 || String.IsNullOrEmpty(password) || password.Length < 8 || password.Length > 200 || password != confirmation)
            { ViewBag.Error = "Mật khẩu phải từ 8 đến 200 ký tự và hai lần nhập phải giống nhau."; return View(); }
            using (var db = new GuildHalContext())
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                var hash = LoginKey(token);
                var ids = db.Database.SqlQuery<int>("SELECT UserId FROM dbo.PasswordResetTokens WITH (UPDLOCK, HOLDLOCK) WHERE TokenHash=@p0 AND UsedAt IS NULL AND ExpiresAt>@p1", hash, DateTime.UtcNow).ToList();
                var resetUserId = ids.Count == 1 ? ids[0] : 0;
                var user = resetUserId != 0 ? db.Users.SingleOrDefault(u => u.Id == resetUserId && u.Status == AccountStates.Active) : null;
                if (user == null) { ViewBag.Error = "Liên kết không hợp lệ hoặc đã hết hạn."; return View(); }
                var salt = new byte[32]; using (var random = RandomNumberGenerator.Create()) random.GetBytes(salt);
                user.PasswordSalt = Convert.ToBase64String(salt); user.PasswordHash = HashPassword(password, salt); user.PasswordChangedAt = DateTime.UtcNow;
                db.SaveChanges();
                db.Database.ExecuteSqlCommand("UPDATE dbo.PasswordResetTokens SET UsedAt=@p0 WHERE UserId=@p1 AND UsedAt IS NULL", DateTime.UtcNow, user.Id);
                transaction.Commit();
            }
            ViewBag.Message = "Đã đổi mật khẩu. Bạn có thể đăng nhập bằng mật khẩu mới."; ViewBag.Token = null; return View();
        }

        private static string HashPassword(string password, byte[] salt)
        {
            using (var derive = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                return Convert.ToBase64String(derive.GetBytes(32));
        }

        private static string LoginKey(string value)
        {
            using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(value ?? "")));
        }

        private static bool VerifyPassword(string password, string saltValue, string expected)
        {
            byte[] actual, target;
            try { actual = Convert.FromBase64String(HashPassword(password, Convert.FromBase64String(saltValue))); target = Convert.FromBase64String(expected); }
            catch (FormatException) { return false; }
            if (actual.Length != target.Length) return false;
            var diff = 0;
            for (var i = 0; i < actual.Length; i++) diff |= actual[i] ^ target[i];
            return diff == 0;
        }
    }
}
