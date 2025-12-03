using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.Services.SubscriptionActions;
using AFHP_NewsSite.ViewModels.Subscription;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

public class SubscriptionService : ISubscriptionService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CategoryService> _logger;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public SubscriptionService(ApplicationDbContext context, ILogger<CategoryService> logger, 
        UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _context = context;
        _logger = logger;
        _userManager = userManager;
        _signInManager = signInManager;
    }
    

    // Get all subscriptions
    public async Task<IReadOnlyList<SubscriptionListItemVM>> GetAllAsync()
    {
        return await _context.SubscriptionTypes
            .OrderBy(s => s.TypeName)
            .Select(s => new SubscriptionListItemVM
            {
                Id = s.Id,
                TypeName = s.TypeName,
                Description = s.Description,
                Price = s.Price,
                // placeholders for now (will be updated when IsActive/CreatedOn exist)
                IsActive = s.IsActive,               
                UserCount = _context.Subscriptions.Count(sub => sub.SubscriptionType.Id == s.Id)
            })
            .ToListAsync();
    }

    public async Task<SubscriptionDetailsItemVM?> GetDetailsAsync(int id)
    {
        return await _context.SubscriptionTypes
            .Where(s => s.Id == id)
            .Select(s => new SubscriptionDetailsItemVM
            {
                Id = s.Id,
                TypeName = s.TypeName,
                Description = s.Description,
                Price = s.Price,
                IsActive = s.IsActive,   
                //UserCount = s.Subscriptions.Count() //To do
            })
            .FirstOrDefaultAsync();
    }

    // Get subscription for editing
    public async Task<SubscriptionEditVM?> GetByIdForEditAsync(int id)
    {
        var s = await _context.SubscriptionTypes.FindAsync(id);
        if (s == null) return null;

        return new SubscriptionEditVM
        {
            Id = s.Id,
            TypeName = s.TypeName,
            Description = s.Description,
            Price = s.Price,
            IsActive = s.IsActive

        };
    }

    // Create new subscription
    public async Task<bool> CreateAsync(SubscriptionCreateVM model)
    {
        var entity = new SubscriptionType
        {
            TypeName = model.TypeName,
            Description = model.Description,
            Price = model.Price,
            IsActive = model.IsActive
        };

        _context.SubscriptionTypes.Add(entity);
        return await _context.SaveChangesAsync() > 0;
    }

    // Update existing subscription
    public async Task<bool> UpdateAsync(SubscriptionEditVM model)
    {
        var existing = await _context.SubscriptionTypes.FindAsync(model.Id);
        if (existing == null) return false;

        existing.TypeName = model.TypeName;
        existing.Description = model.Description;
        existing.Price = model.Price;
        existing.IsActive = model.IsActive;

        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<(bool Success, string Message)> SoftDeleteAsync(int id)
    {
        var s = await _context.SubscriptionTypes.FindAsync(id);
        if (s == null) return (false, "Subscription type not found.");

        try
        {
            s.IsActive = false;
            _context.SubscriptionTypes.Update(s);
            await _context.SaveChangesAsync();

            return (true, "Subscription Type deactivated successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error soft deleting subscription type.");
            return (false, "An error occurred while deactivating the subscription type.");
        }
    }

    public async Task<(bool Success, string Message)> RestoreAsync(int id)
    {
        var s = await _context.SubscriptionTypes.FindAsync(id);
        if (s == null) return (false, "Subscription type not found.");

        try
        {
            s.IsActive = true;
            _context.SubscriptionTypes.Update(s);
            await _context.SaveChangesAsync();

            return (true, "Subscription type restored successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restoring Subscription type.");
            return (false, "An error occurred while restoring the Subscription type.");
        }
    }

    public async Task<(bool IsSuccessful, string StatusMessage)> AssignClaimToUserWithSubscriptionAsync(string userId, string subscriptionTypeName)
    {
        // 1️⃣ Find user
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return (false, "User not found");

        // 2️⃣ Find subscription type by name
        var subscriptionType = await _context.SubscriptionTypes
            .FirstOrDefaultAsync(st => st.TypeName == subscriptionTypeName);

        if (subscriptionType == null)
            return (false, "Subscription type not found");

        // 3️⃣ Find or create subscription record
        var sub = await _context.Subscriptions.FirstOrDefaultAsync(s => s.UserId == userId);
        if (sub == null)
        {
            sub = new Subscription
            {
                UserId = userId,
                SubscriptionTypeId = subscriptionType.Id,
                IsActive = true,
                Created = DateTime.UtcNow,
                Expires = DateTime.UtcNow.AddMonths(1)
            };
            _context.Subscriptions.Add(sub);
        }
        else
        {
            sub.SubscriptionTypeId = subscriptionType.Id;
            sub.IsActive = true;
            sub.Created = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        // 4️⃣ Find claim definition for this subscription type
        var claimDef = await _context.ClaimMasters
            .FirstOrDefaultAsync(c => c.ClaimType == "Subscription"
                                   && c.ClaimValue == subscriptionType.TypeName
                                   && c.IsActive);

        if (claimDef == null)
            return (false, "Claim definition not found in ClaimMaster");

        sub.ClaimMasterId = claimDef.Id;
        await _context.SaveChangesAsync();

        // 5️⃣ Remove old subscription claims
        var existingClaims = await _userManager.GetClaimsAsync(user);
        foreach (var c in existingClaims.Where(c => c.Type == "Subscription"))
            await _userManager.RemoveClaimAsync(user, c);

        // 6️⃣ Add new claim
        await _userManager.AddClaimAsync(user, new Claim(claimDef.ClaimType, claimDef.ClaimValue));

        // 7️⃣ Refresh sign-in so claim is active immediately
        await _signInManager.RefreshSignInAsync(user);

        return (true, $"Claim '{claimDef.ClaimType}={claimDef.ClaimValue}' assigned to {user.Email}");
    }

    public async Task<(bool IsSuccessful, string StatusMessage)> RemoveSubscriptionFromUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return (false, "User not found");

        var sub = await _context.Subscriptions.FirstOrDefaultAsync(s => s.UserId == userId);
        if (sub == null)
            return (false, "No subscription found");

        sub.IsActive = false;
        await _context.SaveChangesAsync();

        // Remove subscription claims
        var existingClaims = await _userManager.GetClaimsAsync(user);
        foreach (var c in existingClaims.Where(c => c.Type == "Subscription"))
            await _userManager.RemoveClaimAsync(user, c);

        await _signInManager.RefreshSignInAsync(user);

        return (true, $"Subscription removed from {user.Email}");
    }

    public async Task<string?> GetUserSubscriptionTypeAsync(string userId)
    {
        var sub = await _context.Subscriptions
            .Include(s => s.SubscriptionType)
            .FirstOrDefaultAsync(s => s.UserId == userId && s.IsActive);

        return sub?.SubscriptionType?.TypeName;
    }

    // Used by SubscriptionController
    public async Task<SubscriptionType?> GetSubscriptionTypeAsync(string typeName)
    {
        var subType = await _context.SubscriptionTypes
            .FirstOrDefaultAsync(st => st.TypeName == typeName);

        return subType;
    }

    //TO DO
    //public async Task<(bool Success, string Message)> RemoveSubscriptionFromUserAsync(string userId)
    //{
    //    var user = await _userManager.FindByIdAsync(userId);
    //    if (user == null) return (false, "User not found");

    //    // Remove subscription record
    //    var sub = await _context.Subscriptions.FirstOrDefaultAsync(s => s.UserId == userId);
    //    if (sub != null)
    //    {
    //        sub.IsActive = false;
    //        await _context.SaveChangesAsync();
    //    }

    //    // Remove claims
    //    var claims = await _userManager.GetClaimsAsync(user);
    //    foreach (var c in claims.Where(c => c.Type == "Subscription"))
    //        await _userManager.RemoveClaimAsync(user, c);

    //    await _signInManager.RefreshSignInAsync(user);

    //    return (true, "Subscription claim removed");
    //}

    
        public async Task<(bool IsSuccessful, string StatusMessage)> AssignClaimAndReaderRoleAsync(string userId, string subscriptionTypeName)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return (false, "User not found");

            // Add subscription claim if not already present
            var claims = await _userManager.GetClaimsAsync(user);
            var hasSubscriptionClaim = claims.Any(c => c.Type == "Subscription");
            if (!hasSubscriptionClaim)
            {
                var claimResult = await _userManager.AddClaimAsync(user, new Claim("Subscription", subscriptionTypeName));
                if (!claimResult.Succeeded)
                    return (false, "Failed to add subscription claim");
            }

            // Assign Reader role if not already assigned
            var isInRole = await _userManager.IsInRoleAsync(user, "Reader");
            if (!isInRole)
            {
                var roleResult = await _userManager.AddToRoleAsync(user, "Reader");
                if (!roleResult.Succeeded)
                    return (false, "Failed to assign Reader role");
            }

            return (true, "Subscription claim and Reader role assigned successfully");
        }
    







}
