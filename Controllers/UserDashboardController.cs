
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FoodRescue.Data;
using FoodRescue.Models;

namespace FoodRescue.Controllers
{
    [Authorize(Roles = "User")]
    public class UserDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public UserDashboardController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var donations = await _context.FoodDonations
                .Where(d => d.UserId == userId)
                .ToListAsync();

            var requests = await _context.FoodRequests
                .Where(r => r.UserId == userId)
                .ToListAsync();

            ViewBag.TotalDonations = donations.Count;

            ViewBag.AvailableDonations = donations.Count(
                d => d.Status == "Available");

            ViewBag.TotalRequests = requests.Count;

            ViewBag.PendingRequests = requests.Count(
                r => r.Status == "Pending");

            return View();
        }
    }
}
