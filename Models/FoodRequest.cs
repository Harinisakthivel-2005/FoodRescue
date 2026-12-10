
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodRescue.Models
{
    public class FoodRequest
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public string? UserId { get; set; }

        [Required]
        public int FoodDonationId { get; set; }

        [Required]
        public string NGOName { get; set; } = "";

        [Required]
        public string ContactPerson { get; set; } = "";

        [Required]
        [Phone]
        public string PhoneNumber { get; set; } = "";

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Requested quantity must be at least 1.")]
        public int RequestedQuantity { get; set; }

        public string Message { get; set; } = "";

        public DateTime RequestDate { get; set; } = DateTime.Now;

        public string Status { get; set; } = "Pending";

        public FoodDonation? FoodDonation { get; set; }
    }
}
