using System;
using System.Linq;
using System.Security.Principal;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace GuildHal.Models
{
    public static class AppRoles
    {
        public const string Guest = "Guest";
        public const string Member = "Member";
        public const string Moderator = "Moderator";
        public const string Admin = "Admin";
    }

    public static class PostStates
    {
        public const string Draft = "Draft";
        public const string Pending = "Pending";
        public const string Published = "Published";
        public const string Rejected = "Rejected";
        public const string Hidden = "Hidden";
    }

    public static class AccountStates
    {
        public const string Active = "Active";
        public const string Banned = "Banned";
    }

    public class RequireRoleAttribute : AuthorizeAttribute
    {
        private readonly string[] _roles;
        public RequireRoleAttribute(params string[] roles) { _roles = roles ?? new string[0]; }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            if (httpContext == null || !httpContext.User.Identity.IsAuthenticated) return false;
            int id;
            if (!Int32.TryParse(AccessContext.UserId(httpContext), out id)) return false;
            string role;
            using (var db = new GuildHalContext())
            {
                var user = db.Users.SingleOrDefault(u => u.Id == id);
                if (user == null || user.Status != AccountStates.Active) return false;
                role = user.Role;
                if (httpContext.Session != null) httpContext.Session["GuildHal.Role"] = role;
            }
            return Array.IndexOf(_roles, role) >= 0;
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            filterContext.HttpContext.Response.SuppressFormsAuthenticationRedirect = true;
            filterContext.Result = new HttpStatusCodeResult(filterContext.HttpContext.User.Identity.IsAuthenticated ? 403 : 401,
                filterContext.HttpContext.User.Identity.IsAuthenticated ? "Bạn không có quyền thực hiện thao tác này." : "Vui lòng đăng nhập.");
        }
    }

    public class RolePrincipal : IPrincipal
    {
        private readonly IIdentity _identity;
        private readonly string _role;
        public RolePrincipal(IIdentity identity, string role) { _identity = identity; _role = role; }
        public IIdentity Identity { get { return _identity; } }
        public bool IsInRole(string role) { return String.Equals(_role, role, StringComparison.OrdinalIgnoreCase); }
    }

    public class RequireNotMutedAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            int id;
            if (!Int32.TryParse(AccessContext.UserId(context.HttpContext), out id)) return;
            using (var db = new GuildHalContext())
            {
                var until = db.Users.Where(u => u.Id == id).Select(u => u.MutedUntil).SingleOrDefault();
                if (until.HasValue && until.Value > DateTime.UtcNow)
                {
                    context.HttpContext.Response.SuppressFormsAuthenticationRedirect = true;
                    context.HttpContext.Response.StatusCode = 403;
                    context.HttpContext.Response.TrySkipIisCustomErrors = true;
                    context.Result = new ContentResult
                    {
                        Content = "Tài khoản đang bị hạn chế tương tác đến " + until.Value.ToString("u") + ".",
                        ContentType = "text/plain",
                        ContentEncoding = System.Text.Encoding.UTF8
                    };
                }
            }
        }
    }

    public class AuditManagementAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuted(ActionExecutedContext context)
        {
            if (context.Exception != null || context.HttpContext.Request.HttpMethod != "POST" || !(context.Result is JsonResult)) return;
            int actor;
            if (!Int32.TryParse(AccessContext.UserId(context.HttpContext), out actor)) return;
            var action = context.ActionDescriptor.ControllerDescriptor.ControllerName + "/" + context.ActionDescriptor.ActionName;
            if (action == "Admin/SaveCategory" || action == "Admin/DeleteCategory") return;
            var target = Convert.ToString(context.RouteData.Values["id"] ?? context.HttpContext.Request["id"]);
            using (var db = new GuildHalContext())
                db.Database.ExecuteSqlCommand("INSERT INTO dbo.SecurityAudit(ActorId, Action, Target) VALUES (@p0,@p1,@p2)", actor, action, String.IsNullOrEmpty(target) ? (object)DBNull.Value : target);
        }
    }

    public static class AccessContext
    {
        public static string UserId(HttpContextBase context)
        {
            var id = context.Session == null ? null : context.Session["GuildHal.UserId"] as string;
            int parsed;
            if (context.User == null || context.User.Identity == null || !context.User.Identity.IsAuthenticated) return null;
            var hasSessionId = Int32.TryParse(id, out parsed);
            using (var db = new GuildHalContext())
            {
                var identityName = context.User.Identity.Name;
                var user = hasSessionId ? db.Users.SingleOrDefault(u => u.Id == parsed && u.Email == identityName) : null;
                if (user == null) user = db.Users.SingleOrDefault(u => u.Email == identityName);
                if (user == null) return null;
                if (user.PasswordChangedAt.HasValue)
                {
                    var cookie = context.Request.Cookies[System.Web.Security.FormsAuthentication.FormsCookieName];
                    System.Web.Security.FormsAuthenticationTicket ticket = null;
                    try { if (cookie != null) ticket = System.Web.Security.FormsAuthentication.Decrypt(cookie.Value); } catch (System.Security.Cryptography.CryptographicException) { }
                    if (ticket == null || ticket.IssueDate.ToUniversalTime() < user.PasswordChangedAt.Value)
                    {
                        if (context.Session != null) { context.Session.Remove("GuildHal.UserId"); context.Session.Remove("GuildHal.Role"); context.Session.Remove("GuildHal.DisplayName"); }
                        return null;
                    }
                }
                if (user.Status == AccountStates.Banned && user.BannedUntil.HasValue && user.BannedUntil.Value <= DateTime.UtcNow)
                {
                    user.Status = AccountStates.Active;
                    user.BannedUntil = null;
                    db.SaveChanges();
                }
                if (user.Status != AccountStates.Active)
                {
                    if (context.Session != null) { context.Session.Remove("GuildHal.UserId"); context.Session.Remove("GuildHal.Role"); context.Session.Remove("GuildHal.DisplayName"); }
                    return null;
                }
                if (context.Session != null)
                {
                    context.Session["GuildHal.UserId"] = user.Id.ToString();
                    context.Session["GuildHal.Role"] = user.Role;
                    context.Session["GuildHal.DisplayName"] = user.DisplayName;
                }
                return user.Id.ToString();
            }
        }
        public static string Role(HttpContextBase context) { return context.Session == null || context.User == null || context.User.Identity == null || !context.User.Identity.IsAuthenticated ? AppRoles.Guest : context.Session["GuildHal.Role"] as string ?? AppRoles.Guest; }
        public static bool IsModerator(string role) { return role == AppRoles.Moderator || role == AppRoles.Admin; }
    }
}
