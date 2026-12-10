
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FoodRescue.Data;
using FoodRescue.Models;

namespace FoodRescue.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ADMIN DASHBOARD
        public async Task<IActionResult> Index()
        {
            ViewBag.TotalDonations =
                await _context.FoodDonations.CountAsync();

            ViewBag.AvailableDonations =
                await _context.FoodDonations
                    .CountAsync(d => d.Status == "Available");

            ViewBag.TotalRequests =
                await _context.FoodRequests.CountAsync();

            ViewBag.PendingRequests =
                await _context.FoodRequests
                    .CountAsync(r => r.Status == "Pending");

            var users = await _userManager.GetUsersInRoleAsync("User");

            ViewBag.TotalUsers = users.Count;

            return View();
        }

        // DISPLAY, SEARCH AND FILTER NGO REQUESTS
        public async Task<IActionResult> Requests(
            string searchString,
            string status)
        {
            var requests = _context.FoodRequests
                .Include(r => r.FoodDonation)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                requests = requests.Where(r =>
                    r.NGOName.Contains(searchString) ||
                    (r.FoodDonation != null &&
                     r.FoodDonation.FoodName.Contains(searchString)));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                requests = requests.Where(r => r.Status == status);
            }

            ViewBag.SearchString = searchString;
            ViewBag.Status = status;

            var requestList = await requests
                .OrderByDescending(r => r.RequestDate)
                .ToListAsync();

            return View(requestList);
        }

        // DISPLAY EDIT FORM
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var request = await _context.FoodRequests
                .Include(r => r.FoodDonation)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null)
            {
                return NotFound();
            }

            if (request.Status != "Pending")
            {
                return BadRequest(
                    "Only pending requests can be edited.");
            }

            ViewBag.Donation = request.FoodDonation;

            return View(request);
        }

        // SAVE EDITED REQUEST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            FoodRequest model)
        {
            var request = await _context.FoodRequests
                .Include(r => r.FoodDonation)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null)
            {
                return NotFound();
            }

            if (request.Status != "Pending")
            {
                return BadRequest(
                    "Only pending requests can be edited.");
            }

            var donation = request.FoodDonation;

            if (donation == null)
            {
                return NotFound();
            }

            if (model.RequestedQuantity < 1 ||
                model.RequestedQuantity > donation.Quantity)
            {
                ModelState.AddModelError(
                    "RequestedQuantity",
                    "Requested quantity must be between 1 and the available food quantity.");
            }

            if (ModelState.IsValid)
            {
                request.NGOName = model.NGOName;
                request.ContactPerson = model.ContactPerson;
                request.PhoneNumber = model.PhoneNumber;
                request.RequestedQuantity = model.RequestedQuantity;
                request.Message = model.Message;

                await _context.SaveChangesAsync();

                TempData["Message"] =
                    "NGO request updated successfully.";

                return RedirectToAction(nameof(Requests));
            }

            ViewBag.Donation = donation;

            return View(model);
        }

        // APPROVE NGO REQUEST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var request = await _context.FoodRequests
                .Include(r => r.FoodDonation)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null)
            {
                return NotFound();
            }

            if (request.Status != "Pending")
            {
                TempData["Message"] =
                    "Only pending requests can be approved.";

                return RedirectToAction(nameof(Requests));
            }

            var donation = request.FoodDonation;

            if (donation == null ||
                donation.Status != "Available" ||
                donation.ConsumeBefore < DateTime.Now ||
                donation.Quantity <= 0)
            {
                TempData["Message"] =
                    "This food donation is no longer available.";

                return RedirectToAction(nameof(Requests));
            }

            if (request.RequestedQuantity <= 0 ||
                request.RequestedQuantity > donation.Quantity)
            {
                TempData["Message"] =
                    "Not enough food quantity is available.";

                return RedirectToAction(nameof(Requests));
            }

            donation.Quantity -= request.RequestedQuantity;

            if (donation.Quantity == 0)
            {
                donation.Status = "Unavailable";
            }

            request.Status = "Approved";

            await _context.SaveChangesAsync();

            TempData["Message"] =
                "NGO request approved successfully.";

            return RedirectToAction(nameof(Requests));
        }

        // REJECT NGO REQUEST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var request = await _context.FoodRequests
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null)
            {
                return NotFound();
            }

            if (request.Status != "Pending")
            {
                TempData["Message"] =
                    "Only pending requests can be rejected.";

                return RedirectToAction(nameof(Requests));
            }

            request.Status = "Rejected";

            await _context.SaveChangesAsync();

            TempData["Message"] =
                "NGO request rejected successfully.";

            return RedirectToAction(nameof(Requests));
        }

        // MANAGE REGISTERED USERS
        public async Task<IActionResult> Users(string searchString)
        {
            var userList =
                await _userManager.GetUsersInRoleAsync("User");

            var users = userList.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                users = users.Where(u =>
                    u.FullName.Contains(searchString) ||
                    (u.Email != null &&
                     u.Email.Contains(searchString)));
            }

            ViewBag.SearchString = searchString;

            var sortedUsers = users
                .OrderBy(u => u.FullName)
                .ToList();

            ViewBag.UserStatuses = new Dictionary<string, bool>();

            foreach (var user in sortedUsers)
            {
                var lockoutEnd =
                    await _userManager.GetLockoutEndDateAsync(user);

                var isDeactivated =
                    lockoutEnd.HasValue &&
                    lockoutEnd.Value > DateTimeOffset.UtcNow;

                ((Dictionary<string, bool>)ViewBag.UserStatuses)
                    [user.Id] = !isDeactivated;
            }

            return View(sortedUsers);
        }

        // DEACTIVATE USER ACCOUNT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateUser(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            if (!await _userManager.IsInRoleAsync(user, "User"))
            {
                return BadRequest(
                    "Only normal user accounts can be deactivated.");
            }

            await _userManager.SetLockoutEnabledAsync(user, true);

            var result = await _userManager.SetLockoutEndDateAsync(
                user, DateTimeOffset.MaxValue);

            if (result.Succeeded)
            {
                TempData["Message"] =
                    "User deactivated successfully.";
            }
            else
            {
                TempData["Message"] =
                    "Unable to deactivate user.";
            }

            return RedirectToAction(nameof(Users));
        }

        // ACTIVATE USER ACCOUNT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivateUser(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            if (!await _userManager.IsInRoleAsync(user, "User"))
            {
                return BadRequest(
                    "Only normal user accounts can be activated.");
            }

            var result = await _userManager.SetLockoutEndDateAsync(
                user, null);

            if (result.Succeeded)
            {
                TempData["Message"] =
                    "User activated successfully.";
            }
            else
            {
                TempData["Message"] =
                    "Unable to activate user.";
            }

            return RedirectToAction(nameof(Users));
        }
    }
}
