using System.ComponentModel.DataAnnotations;

namespace MovieRankingSystem.Models
{
    public class LoginViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        // ❌ REMOVE [Required] from here
        public string? ReturnUrl { get; set; }

        public string? SuccessMessage { get; set; }
    }
}