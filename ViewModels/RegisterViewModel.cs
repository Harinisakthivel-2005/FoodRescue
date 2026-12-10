
using System.ComponentModel.DataAnnotations;

namespace FoodRescue.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Enter your full name.")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Enter your phone number.")]
        [Phone]
        public string PhoneNumber { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        [MinLength(6)]
        public string Password { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = "";
    }
}
