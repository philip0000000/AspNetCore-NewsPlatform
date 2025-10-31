using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Models.DTOs;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.Services.Interfaces;
using AFHP_NewsSite.ViewModels.Employee;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public class UserService : IUserService
{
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

    public async Task<UserDetailsVM?> GetUserDetailsAsync(string userId)
    {
        var user = await _userManager.Users
            .Include(u => u.Subscriptions)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return null;

        var roles = await _userManager.GetRolesAsync(user);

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
            HasSubscription = user.Subscriptions?.Any(s =>
                s.IsPaid && s.IsActive && s.Expires > DateTime.UtcNow) == true,
            Roles = roles.OrderBy(r => r).ToList()
        };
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
        if (model.StopSubscription)
        {
            var activeSubscriptions = user.Subscriptions?
                .Where(s => s.IsActive && s.Expires > DateTime.UtcNow)
                .ToList();

            if (activeSubscriptions != null)
            {
                foreach (var sub in activeSubscriptions)
                {
                    sub.IsActive = false;
                    //sub.CancelledDate = DateTime.UtcNow;
                }
            }
        }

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

    
}
