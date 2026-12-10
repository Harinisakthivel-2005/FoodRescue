using System.ComponentModel.DataAnnotations;

namespace FoodRescue.ViewModels
{
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "Enter your full name.")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Enter your phone number.")]
        [Phone(ErrorMessage = "Enter a valid phone number.")]
        public string PhoneNumber { get; set; } = "";
    }
}