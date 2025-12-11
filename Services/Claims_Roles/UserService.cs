using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Models.DTOs;
using AFHP_NewsSite.Services.Claims_Roles;
using AFHP_NewsSite.Services.Payment;
using AFHP_NewsSite.Services.SubscriptionActions;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Employee;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Stripe;
using System.Security.Claims;

public class UserService : IUserService
{
    private const int MaxPageSize = 100; 

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ApplicationDbContext _context;

    public UserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        ApplicationDbContext context)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
    }

    public async Task<PagedResultVM<UserListItemVM>> GetUsersAsync(UserListFilterVM filter)
    {
        // Normalize paging inputs
        var pageNumber = filter.PageNumber > 0 ? filter.PageNumber : 1;
        var pageSize = filter.PageSize switch
        {
            <= 0 => 10,
            > MaxPageSize => MaxPageSize,
            _ => filter.PageSize
        };

        // Base query (read-only)
        IQueryable<ApplicationUser> query = _userManager.Users.AsNoTracking();

        // Apply search filter
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();
            var searchUpper = search.ToUpperInvariant();

            if (search.Contains('@'))
            {
                query = query.Where(u => u.NormalizedEmail!.StartsWith(searchUpper));
            }
            else
            {
                query = query.Where(u =>
                    u.NormalizedUserName!.StartsWith(searchUpper) ||
                    (u.FirstName ?? "").StartsWith(search) ||
                    (u.LastName ?? "").StartsWith(search));
            }
        }

        // Apply status filters
        if (filter.IsActive.HasValue)
            query = query.Where(u => u.IsActive == filter.IsActive.Value);

        if (filter.EmailConfirmed.HasValue)
            query = query.Where(u => u.EmailConfirmed == filter.EmailConfirmed.Value);

        // Total count for pagination
        var total = await query.CountAsync();

        // Fetch paged results
        var items = await query
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .ThenBy(u => u.Email)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserListItemVM
            {
                Id = u.Id,
                Email = u.Email!,
                FirstName = u.FirstName,
                LastName = u.LastName,
                IsActive = u.IsActive,
                RegistrationDate = u.RegistrationDate,
                //Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
            })
            .ToListAsync();

        return new PagedResultVM<UserListItemVM>
        {
            Items = items,
            TotalCount = total,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }


    public async Task<UserDetailsVM?> GetUserDetailsAsync(string userId)
    {
        var user = await _userManager.Users
            .Include(u => u.Subscriptions)
            .ThenInclude(s => s.Payment)
            .Include(u => u.Subscriptions)
            .ThenInclude(s => s.SubscriptionType)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return null;

        var roles = await _userManager.GetRolesAsync(user);

        //New: Get claims
        var claims = await _userManager.GetClaimsAsync(user);
        var claimTexts = claims
            .OrderBy(c => c.Type).ThenBy(c => c.Value)
            .Select(c => $"{c.Type}:{c.Value}")
            .ToList();

        // TODO: Right now this is only an approximation
        var totalDaysSubscribed = 0m;
        var totalSubscriptionRevenue = 0m;
        if (user.Subscriptions != null)
        {
            var now = DateTime.UtcNow;
            foreach (var s in user.Subscriptions)
            {
                // var months = Math.Ceiling((decimal)(s.Payment.PaidUntilUtc - s.Created).TotalDays / 30m);
                var endDate = s.Payment.PaidUntilUtc > now ? now : s.Payment.PaidUntilUtc;
                var days = (decimal) (endDate - s.Created).TotalDays;
                totalDaysSubscribed += days;
                totalSubscriptionRevenue += (days / 30m) * s.Price; // Approximation
            }
        }
        
        var latestSubscription = user.Subscriptions?.OrderByDescending(s => s.Created).FirstOrDefault();

        return new UserDetailsVM
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            DOB = user.DOB,
            RegistrationDate = user.RegistrationDate,
            IsActive = user.IsActive,
            EmailConfirmed = user.EmailConfirmed,
            Roles = roles.OrderBy(r => r).ToList(),
            Claims = claimTexts,
            LatestSubscription = latestSubscription,
            HasActiveSubscription = latestSubscription?.IsActive == true && latestSubscription?.Expires > DateTime.UtcNow,
            TotalDaysSubscribed = (int) totalDaysSubscribed,
            TotalSubscriptionRevenue = totalSubscriptionRevenue,
        };
    }

    public async Task<EditUserSubscriptionVM?> GetUserSubscriptionsAsync(string userId)
    {
        var user = await _userManager.Users
           .Include(u => u.Subscriptions)
           .ThenInclude(s => s.Payment)
           .Include(u => u.Subscriptions)
           .ThenInclude(s => s.SubscriptionType)
           // .AsNoTracking() need to be tracked when cancelling
           .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
            return null;

        // TODO: Right now this is only an approximation
        var totalMonthsSubscribed = 0m;
        var totalSubscriptionRevenue = 0m;
        if (user.Subscriptions != null)
        {
            foreach (var s in user.Subscriptions)
            {
                var months = Math.Ceiling((decimal)(s.Payment.PaidUntilUtc - s.Created).TotalDays / 30m);
                totalMonthsSubscribed += months;
                totalSubscriptionRevenue += months * s.Price;
            }
        }

        var subscriptions = user.Subscriptions?.OrderByDescending(s => s.Created).ToList();
        var latestSubscription = subscriptions?.FirstOrDefault();

        return new EditUserSubscriptionVM
        {
            UserId = user.Id,
            Email = user.Email,
            FullName = $"{user.FirstName} {user.LastName}",

            Subscriptions = subscriptions,
            LatestSub = latestSubscription
        };
    }

    public async Task UpdateSubscriptionAsync(AFHP_NewsSite.Models.Subscription subscription)
    {
        _context.Subscriptions.Update(subscription);
        await _context.SaveChangesAsync();
    }

    public async Task<UserSummaryDto?> GetUserByIdAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return null;

        var roles = await _userManager.GetRolesAsync(user);

        return new UserSummaryDto
        {
            Id = user.Id,
            Email = user.Email,
            FullName = $"{user.FirstName} {user.LastName}",
            Roles = roles.ToList(),
            IsActive = user.IsActive
        };
    }

    public async Task<bool> CreateUserAsync(string email, string password, string role, string firstName, string lastName)
    {
        // Check if email is already in use
        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser != null)
        {
            Console.WriteLine("Email already in use.");
            return false;
        }

        // Check if role exists
        if (!await _roleManager.RoleExistsAsync(role))
        {
            Console.WriteLine("Role does not exist.");
            return false;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            IsActive = true,
            RegistrationDate = DateTime.UtcNow
        };

        // Try to create the user
        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                Console.WriteLine($"Create error: {error.Description}");
            }
            return false;
        }

        // Try to assign the role
        var roleResult = await _userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            foreach (var error in roleResult.Errors)
            {
                Console.WriteLine($"Role error: {error.Description}");
            }
            return false;
        }

        return true;
    }



    public async Task<bool> UpdateUserAsync(EditUserVM model)
    {
        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user == null) return false;

        // Update basic profile fields
        user.Email = model.Email;
        user.UserName = model.Email;
        user.NormalizedEmail = model.Email.ToUpperInvariant();
        user.NormalizedUserName = model.Email.ToUpperInvariant();
        user.FirstName = model.FirstName;
        user.LastName = model.LastName;
        user.IsActive = model.IsActive;

        // Optional: handle subscription stop flag
        // When getting user with userManager: Subscriptions is not included
        // Any active Subscription should be refunded before inactivating User
        // Admin can use /User/EditUserSubscription: "Cancel And Refund Current Subscription" button instead
        //if (model.StopSubscription)
        //{
        //    var activeSubscriptions = user.Subscriptions?
        //        .Where(s => s.IsActive && s.Expires > DateTime.UtcNow)
        //        .ToList();

        //    if (activeSubscriptions != null)
        //    {
        //        foreach (var sub in activeSubscriptions)
        //        {
        //            sub.IsActive = false;
        //            //sub.CancelledDate = DateTime.UtcNow;
        //        }
        //    }
        //}

        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded;
    }


    public async Task<bool> DeleteUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return false;

        var result = await _userManager.DeleteAsync(user);
        return result.Succeeded;
    }

    public async Task<bool> ToggleUserStatusAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return false;

        user.IsActive = !user.IsActive;
        _context.Users.Update(user);
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> UpdateUserRoleAsync(string userId, string newRole)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null || !await _roleManager.RoleExistsAsync(newRole)) return false;

        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, newRole);

        return true;
    }

    public async Task<UserClaimsEditVM?> GetUserClaimsForEditAsync(string userId)
    {
        var user = await _userManager.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return null;

        var currentClaims = await _userManager.GetClaimsAsync(user);

        var allClaims = await _context.ClaimMasters
            .Where(c => c.IsActive &&
               (c.Category == "User" ||
                c.Category == "Both" ||
                c.Category == "Subscription" ||
                c.Category == "Role"))
            .OrderBy(c => c.ClaimType).ThenBy(c => c.ClaimValue)
            .ToListAsync();

        var vm = new UserClaimsEditVM()
        {
            UserId = user.Id,
            UserName = user.UserName!,
            FullName = $"{user.FirstName} {user.LastName}",
            Claims = allClaims.Select(c => new UserClaimCheckboxItem
            {
                ClaimId = c.Id,
                ClaimType = c.ClaimType,
                ClaimValue = c.ClaimValue,
                Category = c.Category,
                Description = c.Description,
                IsSelected = currentClaims.Any(uc => uc.Type == c.ClaimType && uc.Value == c.ClaimValue)
            }).ToList()
        };
        return vm;
    }


    //Improved version
    public async Task<IdentityResult> UpdateClaimsAsync(string userId, IEnumerable<Guid> selectedClaimIds)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "UserNotFound",
                Description = "User not found."
            });
        }

        // Allowed claims
        var allowedClaims = await _context.ClaimMasters
            .Where(c => c.IsActive && (c.Category == "User" || c.Category == "Both" || c.Category == "Subscription"))
            .ToListAsync();

        // Selected claims from allowed set
        var selected = allowedClaims
            .Where(c => selectedClaimIds.Contains(c.Id))
            .Distinct()
            .ToList();

        // Validation: ensure all selected IDs were valid
        if (selected.Count != selectedClaimIds.Count())
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "InvalidClaims",
                Description = "One or more selected claims are invalid."
            });
        }

        // Current claims
        var currentClaims = await _userManager.GetClaimsAsync(user);

        // Remove claims that are no longer selected
        foreach (var claim in currentClaims)
        {
            if (!selected.Any(c => c.ClaimType == claim.Type && c.ClaimValue == claim.Value))
            {
                await _userManager.RemoveClaimAsync(user, claim);
            }
        }

        // Add new claims that are not already assigned
        foreach (var claim in selected)
        {
            if (!currentClaims.Any(c => c.Type == claim.ClaimType && c.Value == claim.ClaimValue))
            {
                await _userManager.AddClaimAsync(user, new Claim(claim.ClaimType, claim.ClaimValue));
            }
        }

        return IdentityResult.Success;
    }




}
