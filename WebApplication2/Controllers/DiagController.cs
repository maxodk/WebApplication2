using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Npgsql;
using System.Threading.Tasks;

namespace WebApplication2.Controllers
{
    public class DiagController : Controller
    {
        private readonly IConfiguration _config;

        public DiagController(IConfiguration config)
        {
            _config = config;
        }

        public async Task<IActionResult> Db()
        {
            var cs = _config.GetConnectionString("Pg");
            await using var conn = new NpgsqlConnection(cs);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("SELECT version();", conn);
            var version = (string)await cmd.ExecuteScalarAsync();

            return Content("Підключення успішне!\nPostgreSQL: " + version);
        }
        public IActionResult Index()
        {
            return View();
        }
    }
}
