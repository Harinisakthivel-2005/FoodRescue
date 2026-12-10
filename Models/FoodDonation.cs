
using System;
using System.ComponentModel.DataAnnotations;

namespace FoodRescue.Models
{
    public class FoodDonation
    {
        public int Id { get; set; }
        public string? UserId { get; set; }

        [Required]
        public string RestaurantName { get; set; } = "";

        [Required]
        public string FoodName { get; set; } = "";

        [Required]
        public int Quantity { get; set; }

        public string Description { get; set; } = "";

        [Required]
        public string Location { get; set; } = "";

        public DateTime ConsumeBefore { get; set; }

        public string Status { get; set; } = "Available";
    }
}
