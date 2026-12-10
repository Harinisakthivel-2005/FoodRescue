
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FoodRescue.Data;
using FoodRescue.Models;

namespace FoodRescue.Controllers
{
    [Authorize(Roles = "User,Admin")]
    public class FoodRequestController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public FoodRequestController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Display, Search and Filter available food donations
        public IActionResult Index(string searchString, string location)
        {
            var donations = _context.FoodDonations
                .Where(d => d.Status == "Available"
                         && d.ConsumeBefore >= DateTime.Today)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                donations = donations.Where(d =>
                    d.FoodName.Contains(searchString) ||
                    d.RestaurantName.Contains(searchString));
            }

            if (!string.IsNullOrWhiteSpace(location))
            {
                donations = donations.Where(d =>
                    d.Location.Contains(location));
            }

            ViewBag.SearchString = searchString;
            ViewBag.Location = location;

            return View(donations
                .OrderByDescending(d => d.Id)
                .ToList());
        }

        // Display request form
        public IActionResult Create(int id)
        {
            var donation = _context.FoodDonations.Find(id);

            if (donation == null ||
                donation.Status != "Available" ||
                donation.ConsumeBefore.Date < DateTime.Today)
            {
                return NotFound();
            }

            ViewBag.Donation = donation;

            return View();
        }

        // Save NGO request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(FoodRequest request)
        {
            var donation = _context.FoodDonations
                .FirstOrDefault(d => d.Id == request.FoodDonationId);

            if (donation == null ||
                donation.Status != "Available" ||
                donation.ConsumeBefore.Date < DateTime.Today)
            {
                return NotFound();
            }

            if (request.RequestedQuantity > donation.Quantity)
            {
                ModelState.AddModelError(
                    "RequestedQuantity",
                    "Requested quantity cannot exceed available quantity.");
            }

            if (ModelState.IsValid)
            {
                request.Id = 0;

                // Assign the logged-in user's ID
                request.UserId = _userManager.GetUserId(User);

                request.RequestDate = DateTime.Now;
                request.Status = "Pending";

                _context.FoodRequests.Add(request);
                _context.SaveChanges();

                TempData["Message"] =
                    "Food request submitted successfully.";

                return RedirectToAction("MyRequests");
            }

            ViewBag.Donation = donation;

            return View(request);
        }

        // Display submitted requests
        public IActionResult MyRequests()
        {
            var requests = _context.FoodRequests
                .Include(r => r.FoodDonation)
                .AsQueryable();

            // Admin can view all requests
            // User can view only their own requests
            if (!User.IsInRole("Admin"))
            {
                var userId = _userManager.GetUserId(User);

                requests = requests.Where(r => r.UserId == userId);
            }

            return View(requests
                .OrderByDescending(r => r.RequestDate)
                .ToList());
        }

        // Display request details
        public IActionResult Details(int id)
        {
            var request = _context.FoodRequests
                .Include(r => r.FoodDonation)
                .FirstOrDefault(r => r.Id == id);

            if (request == null)
            {
                return NotFound();
            }

            // Check request ownership
            if (!CanManageRequest(request))
            {
                return Forbid();
            }

            return View(request);
        }

        // Cancel pending request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancel(int id)
        {
            var request = _context.FoodRequests
                .FirstOrDefault(r => r.Id == id);

            if (request == null)
            {
                return NotFound();
            }

            // Check request ownership
            if (!CanManageRequest(request))
            {
                return Forbid();
            }

            if (request.Status != "Pending")
            {
                TempData["Message"] =
                    "Only pending requests can be cancelled.";

                return RedirectToAction("MyRequests");
            }

            request.Status = "Cancelled";

            _context.SaveChanges();

            TempData["Message"] =
                "Your food request has been cancelled successfully.";

            return RedirectToAction("MyRequests");
        }

        // Check request ownership
        private bool CanManageRequest(FoodRequest request)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            var currentUserId = _userManager.GetUserId(User);

            return request.UserId != null &&
                   request.UserId == currentUserId;
        }
    }
}
