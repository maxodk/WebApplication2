using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Security.Claims;
using WebApplication2.Models;
using WebApplication2.Models.DBModels;
using WebApplication2.Models.ViewModels;

namespace WebApplication2.Controllers
{
    public class AccountController : Controller
    {
        private readonly IConfiguration _config;
        public AccountController(IConfiguration config) => _config = config;

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel vm, string? returnUrl = null)
        {
            if (!ModelState.IsValid) { ViewData["ReturnUrl"] = returnUrl; return View(vm); }

            var cs = _config.GetConnectionString("Pg");
            await using var conn = new NpgsqlConnection(cs);
            await conn.OpenAsync();

            const string sql = @"
                SELECT id, username, email, is_admin
                FROM public.users
                WHERE username=@u AND password_hash = crypt(@p, password_hash)
                LIMIT 1;";
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("u", vm.Username);
            cmd.Parameters.AddWithValue("p", vm.Password);

            await using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync())
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                ViewData["ReturnUrl"] = returnUrl;
                return View(vm);
            }
            var isAdmin = r.GetBoolean(3);
            await SignInAsync(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetBoolean(3));

            if (isAdmin)
                return RedirectToAction("Index", "Users");

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register(string? returnUrl = null)
            => View(new RegisterViewModel { ReturnUrl = returnUrl });

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var cs = _config.GetConnectionString("Pg");
            await using var conn = new NpgsqlConnection(cs);
            await conn.OpenAsync();

            const string existsSql = @"
                SELECT EXISTS(
                    SELECT 1 FROM public.users 
                    WHERE LOWER(username)=LOWER(@u) OR LOWER(email)=LOWER(@e)
                );";
            await using (var ex = new NpgsqlCommand(existsSql, conn))
            {
                ex.Parameters.AddWithValue("u", vm.Username);
                ex.Parameters.AddWithValue("e", vm.Email);
                if ((bool)await ex.ExecuteScalarAsync())
                {
                    ModelState.AddModelError(string.Empty, "Username or email already in use.");
                    return View(vm);
                }
            }

            const string insertSql = @"
                INSERT INTO public.users (username, email, password_hash, is_admin)
                VALUES (@u, @e, crypt(@p, gen_salt('bf')), FALSE)
                RETURNING id, username, email;";

            int id; string uname, email;
            await using (var ins = new NpgsqlCommand(insertSql, conn))
            {
                ins.Parameters.AddWithValue("u", vm.Username);
                ins.Parameters.AddWithValue("e", vm.Email);
                ins.Parameters.AddWithValue("p", vm.Password);
                await using var rr = await ins.ExecuteReaderAsync();
                if (!await rr.ReadAsync())
                {
                    ModelState.AddModelError(string.Empty, "Failed to create user.");
                    return View(vm);
                }
                id = rr.GetInt32(0); uname = rr.GetString(1); email = rr.GetString(2);
            }

            await SignInAsync(id, uname, email,false);

            if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
                return Redirect(vm.ReturnUrl);
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        private async Task SignInAsync(int id, string username, string email,bool isAdmin)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, id.ToString()),
                new(ClaimTypes.Name, username),
                new(ClaimTypes.Email, email)
            };

            if (isAdmin)
                claims.Add(new Claim(ClaimTypes.Role, "Admin"));

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties { IsPersistent = true }
            );
        }
    
    }
}
