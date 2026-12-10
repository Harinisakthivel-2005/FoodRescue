
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FoodRescue.Data;
using FoodRescue.Models;

namespace FoodRescue.Controllers
{
    [Authorize(Roles = "User,Admin")]
    public class FoodDonationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public FoodDonationController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // DISPLAY, SEARCH AND FILTER DONATIONS
        public async Task<IActionResult> Index(
            string searchString,
            string status)
        {
            var donations = _context.FoodDonations.AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var userId = _userManager.GetUserId(User);

                donations = donations.Where(d => d.UserId == userId);
            }

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                donations = donations.Where(d =>
                    d.FoodName.Contains(searchString) ||
                    d.RestaurantName.Contains(searchString));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                donations = donations.Where(d => d.Status == status);
            }

            ViewBag.SearchString = searchString;
            ViewBag.Status = status;

            var donationList = await donations
                .OrderByDescending(d => d.Id)
                .ToListAsync();

            return View(donationList);
        }

        // DISPLAY CREATE FORM
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // SAVE NEW DONATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FoodDonation donation)
        {
            if (donation.Quantity <= 0)
            {
                ModelState.AddModelError(
                    "Quantity",
                    "Quantity must be greater than zero.");
            }

            if (donation.ConsumeBefore <= DateTime.Now)
            {
                ModelState.AddModelError(
                    "ConsumeBefore",
                    "Expiry date must be in the future.");
            }

            if (ModelState.IsValid)
            {
                donation.UserId = _userManager.GetUserId(User);
                donation.Status = "Available";

                _context.FoodDonations.Add(donation);

                await _context.SaveChangesAsync();

                TempData["Message"] =
                    "Food donation added successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(donation);
        }

        // DISPLAY EDIT FORM
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var donation = await _context.FoodDonations
                .FirstOrDefaultAsync(d => d.Id == id);

            if (donation == null)
            {
                return NotFound();
            }

            if (!CanManageDonation(donation))
            {
                return Forbid();
            }

            return View(donation);
        }

        // SAVE EDITED DONATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            FoodDonation donation)
        {
            if (id != donation.Id)
            {
                return BadRequest();
            }

            var existingDonation = await _context.FoodDonations
                .FirstOrDefaultAsync(d => d.Id == id);

            if (existingDonation == null)
            {
                return NotFound();
            }

            if (!CanManageDonation(existingDonation))
            {
                return Forbid();
            }

            if (donation.Quantity <= 0)
            {
                ModelState.AddModelError(
                    "Quantity",
                    "Quantity must be greater than zero.");
            }

            if (donation.ConsumeBefore <= DateTime.Now)
            {
                ModelState.AddModelError(
                    "ConsumeBefore",
                    "Expiry date must be in the future.");
            }

            if (ModelState.IsValid)
            {
                existingDonation.RestaurantName =
                    donation.RestaurantName;

                existingDonation.FoodName =
                    donation.FoodName;

                existingDonation.Quantity =
                    donation.Quantity;

                existingDonation.Description =
                    donation.Description;

                existingDonation.Location =
                    donation.Location;

                existingDonation.ConsumeBefore =
                    donation.ConsumeBefore;

                await _context.SaveChangesAsync();

                TempData["Message"] =
                    "Food donation updated successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(donation);
        }

        // CHANGE DONATION AVAILABILITY
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(int id)
        {
            var donation = await _context.FoodDonations
                .FirstOrDefaultAsync(d => d.Id == id);

            if (donation == null)
            {
                return NotFound();
            }

            if (!CanManageDonation(donation))
            {
                return Forbid();
            }

            if (donation.Status == "Available")
            {
                donation.Status = "Unavailable";
            }
            else
            {
                if (donation.Quantity <= 0 ||
                    donation.ConsumeBefore <= DateTime.Now)
                {
                    TempData["Message"] =
                        "Expired or empty donations cannot be made available.";

                    return RedirectToAction(nameof(Index));
                }

                donation.Status = "Available";
            }

            await _context.SaveChangesAsync();

            TempData["Message"] =
                "Donation availability updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // DISPLAY DELETE CONFIRMATION
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var donation = await _context.FoodDonations
                .FirstOrDefaultAsync(d => d.Id == id);

            if (donation == null)
            {
                return NotFound();
            }

            if (!CanManageDonation(donation))
            {
                return Forbid();
            }

            return View(donation);
        }

        // DELETE DONATION
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var donation = await _context.FoodDonations
                .FirstOrDefaultAsync(d => d.Id == id);

            if (donation == null)
            {
                return NotFound();
            }

            if (!CanManageDonation(donation))
            {
                return Forbid();
            }

            bool hasRequests = await _context.FoodRequests
                .AnyAsync(r => r.FoodDonationId == id);

            if (hasRequests)
            {
                TempData["Message"] =
                    "This donation cannot be deleted because requests are associated with it.";

                return RedirectToAction(nameof(Index));
            }

            _context.FoodDonations.Remove(donation);

            await _context.SaveChangesAsync();

            TempData["Message"] =
                "Food donation deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ADMIN: VIEW, SEARCH AND FILTER ALL DONATIONS
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminDonations(
            string searchString,
            string status)
        {
            var donations = _context.FoodDonations.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                donations = donations.Where(d =>
                    d.FoodName.Contains(searchString) ||
                    d.RestaurantName.Contains(searchString));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                donations = donations.Where(d => d.Status == status);
            }

            ViewBag.SearchString = searchString;
            ViewBag.Status = status;

            var donationList = await donations
                .OrderByDescending(d => d.Id)
                .ToListAsync();

            ViewBag.TotalDonations = donationList.Count;

            ViewBag.AvailableDonations =
                donationList.Count(d => d.Status == "Available");

            ViewBag.UnavailableDonations =
                donationList.Count(d => d.Status == "Unavailable");

            var users = await _userManager.Users.ToListAsync();

            ViewBag.DonorDetails = users.ToDictionary(
                u => u.Id,
                u => new
                {
                    u.FullName,
                    u.Email,
                    u.PhoneNumber
                });

            return View(donationList);
        }

        // ADMIN: VIEW INDIVIDUAL DONATION DETAILS
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Details(int id)
        {
            var donation = await _context.FoodDonations
                .FirstOrDefaultAsync(d => d.Id == id);

            if (donation == null)
            {
                return NotFound();
            }

            var donor = await _userManager.FindByIdAsync(
                donation.UserId ?? "");

            ViewBag.DonorName = donor?.FullName ?? "Unknown";
            ViewBag.DonorEmail = donor?.Email ?? "Not Available";
            ViewBag.DonorPhone = donor?.PhoneNumber ?? "Not Available";

            return View(donation);
        }

        // CHECK DONATION OWNERSHIP
        private bool CanManageDonation(FoodDonation donation)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            var currentUserId = _userManager.GetUserId(User);

            return donation.UserId != null &&
                   donation.UserId == currentUserId;
        }
    }
}
