using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services.Claims_Roles;
using AFHP_NewsSite.Services.Payment;
using AFHP_NewsSite.Services.SubscriptionActions;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Employee;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;


namespace AFHP_NewsSite.Controllers
{
   
    [Authorize]
    public class UserController : Controller
    {
        private readonly IUserService _userService;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly Logger<UserController> _logger;
        private readonly ISubscriptionStatusService _subscriptionStatusService;
        private readonly IPaymentProcessorHandler _paymentProcessorHandler;

        public UserController(
            IUserService userService,
            RoleManager<ApplicationRole> roleManager,
            ISubscriptionStatusService subscriptionStatusService,
            IPaymentProcessorHandler paymentProcessorHandler)
        {
            _userService = userService;
            _roleManager = roleManager;
            _subscriptionStatusService = subscriptionStatusService;
            _paymentProcessorHandler = paymentProcessorHandler;
        }

        public IActionResult Welcome()
        {
            
            // Check subscription claim
            if (!User.HasClaim(c => c.Type == "Subscription"))
            {
                // redirect non-subscribers to Home/Index or AccessDenied
                return RedirectToAction("Index", "Home");
            }

            // If user has a subscription claim, show the view
            return View();
        }

        public IActionResult Events()
        {
            return View();
        }


        //Not used, will be used to display users with subscriptions in future

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] UserListFilterVM filter)
        {
           
            try
            {
                var result = await _userService.GetUsersAsync(filter);
                ViewBag.Filter = filter;
                return View(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading users list.");
                SetError("We couldn’t load the users right now. Please try again.");
                return View(new PagedResultVM<UserListItemVM>()); // empty model to avoid null view
            }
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
                StopSubscription = !userDetails.HasActiveSubscription // pre-fill based on current status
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
        [HttpGet]
        public async Task<IActionResult> EditUserSubscription(string userId)
        {
            var viewModel = await _userService.GetUserSubscriptionsAsync(userId);
            if (viewModel == null)
                return NotFound();

            return View(viewModel);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> EditUserSubscription(string userId, string paymentSubscriptionId, string action)
        {
            var viewModel = await _userService.GetUserSubscriptionsAsync(userId);
            if (viewModel == null)
                return NotFound();

            var subscriptions = viewModel.Subscriptions ?? new();
            var currentSubscription = subscriptions.FirstOrDefault(s => s.Payment.SubscriptionId == paymentSubscriptionId);
            if (currentSubscription == null)
                return View(viewModel);

            if (!_subscriptionStatusService.CanCancel(currentSubscription))
                return View(viewModel);

            var currentPayment = currentSubscription.Payment;
            var paymentService = _paymentProcessorHandler.GetPaymentManager(currentPayment.PaymentProcessor);

            try
            {
                if (action == "cancel")
                {
                    var success = await paymentService.SetCancelAtPeriodEndAsync(currentPayment.SubscriptionId, true);
                    if (success)
                    {
                        // Update database
                        currentPayment.NextBillingUtc = null;
                        await _userService.UpdateSubscriptionAsync(currentSubscription);
                    }
                }

                if (action == "refund")
                {
                    var success = await paymentService.CancelAndRefundAsync(currentPayment.SubscriptionId);
                    if (success)
                    {
                        // Update old subscription
                        var now = DateTime.UtcNow;
                        currentSubscription.IsActive = true; // If true, SubscriptionMaintenanceFunction will handle removing Claim
                        currentSubscription.Expires = now;
                        currentSubscription.Payment.NextBillingUtc = null;
                        currentSubscription.Payment.PaidUntilUtc = now;
                        await _userService.UpdateSubscriptionAsync(currentSubscription);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("Unexpected exception: {Message}", ex.Message);
            }

            return View(viewModel);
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

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> ManageClaims(string userId)
        {
            var userClaimsEditVM = await _userService.GetUserClaimsForEditAsync(userId);
            if (userClaimsEditVM == null)
            {
                SetError("User not found.");
                return RedirectToAction("Users", "AdminOperations");
            }
            return View(userClaimsEditVM);
        }
        
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManageClaims(UserClaimsEditVM model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // Collect selected claim IDs
                var selectedClaimIds = model.Claims
                    .Where(c => c.IsSelected)
                    .Select(c => c.ClaimId)
                    .ToList();

                // Update claims via service
                var result = await _userService.UpdateClaimsAsync(model.UserId, selectedClaimIds);

                if (result.Succeeded)
                {
                    SetSuccess("User claims were updated successfully.");
                    return RedirectToAction(nameof(UserDetails), new { userId = model.UserId });
                }

                // Handle known validation-style errors
                if (result.Errors.Any(e =>
                    string.Equals(e.Code, "InvalidClaimSelection", StringComparison.OrdinalIgnoreCase)))
                {
                    SetError("One or more selected claims are not assignable to users. Please refresh and try again.");
                }

                AddIdentityErrors(result);
            }
            catch (DbUpdateException dbx)
            {
                _logger.LogError(dbx, "Database error while updating claims for user {UserId}", model.UserId);
                SetError("We couldn’t update claims due to a database error. Please try again.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error updating claims for user {UserId}", model.UserId);
                SetError("An unexpected error occurred while updating claims.");
            }

            // Reload claims for redisplay if something failed
            var reload = await _userService.GetUserClaimsForEditAsync(model.UserId);
            return View(reload ?? model);
        }


        // Helper methods for setting TempData messages and adding Identity errors
        private void SetError(string message)
        {
            TempData["Error"] = message;
        }

        private void SetSuccess(string message)
        {
            TempData["Success"] = message;
        }
        private void AddIdentityErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }



    }
}
