using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.Services.Interfaces;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Employee;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;


namespace AFHP_NewsSite.Controllers
{
   
    [Authorize]
    public class UserController : Controller
    {
        private readonly IUserService _userService;
        private readonly RoleManager<ApplicationRole> _roleManager;

        public UserController(IUserService userService, RoleManager<ApplicationRole> roleManager)
        {
            _userService = userService;
            _roleManager = roleManager;
        }

        [HttpGet]
        public async Task<IActionResult> UserDetails(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return BadRequest("User ID is required.");

            var userDetails = await _userService.GetUserDetailsAsync(userId);
            if (userDetails == null)
                return NotFound();

            return View(userDetails);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> EditUser(string userId)
        {
            var userDetails = await _userService.GetUserDetailsAsync(userId);
            if (userDetails == null) return NotFound();

            var vm = new EditUserVM
            {
                UserId = userDetails.Id,
                Email = userDetails.Email,
                FirstName = userDetails.FirstName,
                LastName = userDetails.LastName,
                IsActive = userDetails.IsActive,
                StopSubscription = !userDetails.HasSubscription // pre-fill based on current status
            };

            return View(vm);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> EditUser(EditUserVM model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please correct the form.";
                return View(model);
            }

            var success = await _userService.UpdateUserAsync(model);
            TempData[success ? "Success" : "Error"] = success
                ? "User updated successfully."
                : "Failed to update user.";

            return RedirectToAction("UserDetails", new { userId = model.UserId });
        }


        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> EditUserRole(string userId)
        {
            var user = await _userService.GetUserByIdAsync(userId);
            if (user == null) return NotFound();

            var currentRole = user.Roles.FirstOrDefault() ?? "None";

            var availableRoles = await _roleManager.Roles
                .OrderBy(r => r.Name)
                .Select(r => new SelectListItem
                {
                    Value = r.Name,
                    Text = r.Name
                })
                .ToListAsync();

            var vm = new EditUserRoleVM
            {
                UserId = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                CurrentRole = currentRole,
                NewRole = currentRole,
                AvailableRoles = availableRoles
            };

            return View(vm);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> EditUserRole(EditUserRoleVM model)
        {
            if (!ModelState.IsValid)
            {
                model.AvailableRoles = await _roleManager.Roles
                    .OrderBy(r => r.Name)
                    .Select(r => new SelectListItem
                    {
                        Value = r.Name,
                        Text = r.Name
                    })
                    .ToListAsync();

                TempData["Error"] = "Please correct the errors and try again.";
                return View(model);
            }

            var success = await _userService.UpdateUserRoleAsync(model.UserId, model.NewRole);
            TempData[success ? "Success" : "Error"] = success
                ? "User role updated successfully."
                : "Failed to update user role.";

            return RedirectToAction("Users", "AdminOperations");
        }



        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> ToggleUserStatus(string userId)
        {
            var success = await _userService.ToggleUserStatusAsync(userId);
            TempData[success ? "Success" : "Error"] = success
                ? "User status updated."
                : "Failed to update user status.";

            return RedirectToAction("Users", "AdminOperations");
        }


        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var success = await _userService.DeleteUserAsync(userId);
            TempData[success ? "Success" : "Error"] = success
                ? "User deleted successfully."
                : "Failed to delete user.";

            return RedirectToAction("Users", "AdminOperations");
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> AddNewUser()
        {
            var roles = await _roleManager.Roles
                .Where(r => r.IsActive)
                .OrderBy(r => r.Name)
                .Select(r => new SelectListItem
                {
                    Value = r.Name,
                    Text = r.Name
                })
                .ToListAsync();

            var vm = new AddEmployeeVM
            {
                AvailableRoles = roles
            };

            return View(vm);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> AddNewUser(AddEmployeeVM model)
        {
            if (!ModelState.IsValid)
            {
                model.AvailableRoles = await _roleManager.Roles
                    .Where(r => r.IsActive)
                    .OrderBy(r => r.Name)
                    .Select(r => new SelectListItem
                    {
                        Value = r.Name,
                        Text = r.Name
                    })
                    .ToListAsync();

                TempData["Error"] = "Please correct the highlighted errors.";
                return View(model);
            }

            var success = await _userService.CreateUserAsync(
                model.Email,
                model.Password,
                model.SelectedRole,
                model.FirstName,
                model.LastName
            );

            if (!success)
            {
                model.AvailableRoles = await _roleManager.Roles
                    .Where(r => r.IsActive)
                    .OrderBy(r => r.Name)
                    .Select(r => new SelectListItem
                    {
                        Value = r.Name,
                        Text = r.Name
                    })
                    .ToListAsync();

                TempData["Error"] = "User creation failed. Please check input or try again.";
                return View(model);
            }

            TempData["Success"] = "User created successfully.";
            return RedirectToAction("Users", "AdminOperations");
        }


    }
}
