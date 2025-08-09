using System.ComponentModel.DataAnnotations;

namespace WebApplication2.Models.ViewModels
{
    public class EditUserViewModel
    {
        public int Id { get; set; }

        [Required, StringLength(32, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(128)]
        public string Email { get; set; } = string.Empty;
    }
}
