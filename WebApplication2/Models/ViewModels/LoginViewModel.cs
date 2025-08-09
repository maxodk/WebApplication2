using System.ComponentModel.DataAnnotations;

namespace WebApplication2.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required, StringLength(32, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;

        [Required, StringLength(64, MinimumLength = 6)]
        public string Password { get; set; } = string.Empty;
    }
}
