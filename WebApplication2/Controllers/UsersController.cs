using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Npgsql;
using WebApplication2.Models;
using WebApplication2.Models.DBModels;
using WebApplication2.Models.ViewModels;

namespace WebApplication2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
       
        private readonly IConfiguration _config;
        public UsersController(IConfiguration config) => _config = config;
        
        public async Task<IActionResult> Index()
        {
            var cs = _config.GetConnectionString("Pg");
            var users = new List<User>();

            await using var conn = new NpgsqlConnection(cs);
            await conn.OpenAsync();

            var sql = "SELECT id, username, email, password_hash FROM public.users ORDER BY id";
            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                users.Add(new User
                {
                    Id = reader.GetInt32(0),
                    Username = reader.GetString(1),
                    Email = reader.GetString(2),
                    PasswordHash = reader.GetString(3)
                });
            }

            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var cs = _config.GetConnectionString("Pg");
            await using var conn = new NpgsqlConnection(cs);
            await conn.OpenAsync();

            const string sql = "SELECT id, username, email FROM public.users WHERE id=@id";
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var vm = new EditUserViewModel
                {
                    Id = reader.GetInt32(0),
                    Username = reader.GetString(1),
                    Email = reader.GetString(2)
                };
                return View(vm);
            }

            return NotFound();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditUserViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var cs = _config.GetConnectionString("Pg");
            await using var conn = new NpgsqlConnection(cs);
            await conn.OpenAsync();

            const string sql = @"
        UPDATE public.users 
        SET username=@u, email=@e
        WHERE id=@id";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("u", vm.Username);
            cmd.Parameters.AddWithValue("e", vm.Email);
            cmd.Parameters.AddWithValue("id", vm.Id);

            var rows = await cmd.ExecuteNonQueryAsync();
            if (rows != 1)
            {
                ModelState.AddModelError(string.Empty, "Update failed");
                return View(vm);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var cs = _config.GetConnectionString("Pg");
            await using var conn = new Npgsql.NpgsqlConnection(cs);
            await conn.OpenAsync();

            const string sql = "SELECT id, username, email FROM public.users WHERE id=@id";
            await using var cmd = new Npgsql.NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);

            await using var r = await cmd.ExecuteReaderAsync();
            if (await r.ReadAsync())
            {
                var vm = new EditUserViewModel
                {
                    Id = r.GetInt32(0),
                    Username = r.GetString(1),
                    Email = r.GetString(2)
                };
                return View(vm);
            }
            return NotFound();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var cs = _config.GetConnectionString("Pg");
            await using var conn = new Npgsql.NpgsqlConnection(cs);
            await conn.OpenAsync();

            const string sql = "DELETE FROM public.users WHERE id=@id";
            await using var cmd = new Npgsql.NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);

            var rows = await cmd.ExecuteNonQueryAsync();
            if (rows != 1)
            {
                TempData["Error"] = "Failed to delete user.";
            }
            return RedirectToAction(nameof(Index));
        }

    }
}
