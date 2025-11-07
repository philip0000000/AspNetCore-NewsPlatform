using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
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

    //public async Task<(bool Success, string Message)> AssignSubscriptionToUserAsync(string userId, int subscriptionTypeId)
    //{
    //    var user = await _userManager.FindByIdAsync(userId);
    //    if (user == null) return (false, "User not found");

    //    // 1️⃣ Update or create subscription record
    //    var sub = await _context.Subscriptions
    //        .Include(s => s.SubscriptionType)
    //        .Include(s => s.ClaimMaster) // eager load claim definition
    //        .FirstOrDefaultAsync(s => s.UserId == userId);

    //    if (sub == null)
    //    {
    //        sub = new Subscription
    //        {
    //            UserId = userId,
    //            SubscriptionTypeId = subscriptionTypeId,
    //            IsActive = true,
    //            Created = DateTime.UtcNow,
    //            Expires = DateTime.UtcNow.AddMonths(1) // example expiry
    //        };

    //        // link to ClaimMaster based on SubscriptionType
    //        var claimDef = await _context.ClaimMasters
    //            .FirstOrDefaultAsync(c => c.ClaimType == "Subscription"
    //                                   && c.ClaimValue == sub.SubscriptionType.Name
    //                                   && c.IsActive);

    //        if (claimDef == null)
    //            return (false, "Claim definition not found in ClaimMaster");

    //        sub.ClaimMasterId = claimDef.Id;
    //        _context.Subscriptions.Add(sub);
    //    }
    //    else
    //    {
    //        sub.SubscriptionTypeId = subscriptionTypeId;
    //        sub.IsActive = true;

    //        var claimDef = await _context.ClaimMasters
    //            .FirstOrDefaultAsync(c => c.ClaimType == "Subscription"
    //                                   && c.ClaimValue == sub.SubscriptionType.Name
    //                                   && c.IsActive);

    //        if (claimDef == null)
    //            return (false, "Claim definition not found in ClaimMaster");

    //        sub.ClaimMasterId = claimDef.Id;
    //    }

    //    await _context.SaveChangesAsync();

    //    // 2️⃣ Get claim definition from subscription
    //    var claimMaster = await _context.ClaimMasters
    //        .FirstOrDefaultAsync(c => c.Id == sub.ClaimMasterId && c.IsActive);

    //    if (claimMaster == null)
    //        return (false, "Claim definition not found in ClaimMaster");

    //    // 3️⃣ Remove old subscription claims
    //    var existingClaims = await _userManager.GetClaimsAsync(user);
    //    foreach (var c in existingClaims.Where(c => c.Type == "Subscription"))
    //        await _userManager.RemoveClaimAsync(user, c);

    //    // 4️⃣ Add new claim
    //    await _userManager.AddClaimAsync(user, new Claim(claimMaster.ClaimType, claimMaster.ClaimValue));

    //    // 5️⃣ Refresh cookie so claim is active immediately
    //    await _signInManager.RefreshSignInAsync(user);

    //    return (true, $"Subscription {claimMaster.ClaimValue} assigned to {user.Email}");
    //}

    public async Task<(bool Success, string Message)> RemoveSubscriptionFromUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return (false, "User not found");

        // Remove subscription record
        var sub = await _context.Subscriptions.FirstOrDefaultAsync(s => s.UserId == userId);
        if (sub != null)
        {
            sub.IsActive = false;
            await _context.SaveChangesAsync();
        }

        // Remove claims
        var claims = await _userManager.GetClaimsAsync(user);
        foreach (var c in claims.Where(c => c.Type == "Subscription"))
            await _userManager.RemoveClaimAsync(user, c);

        await _signInManager.RefreshSignInAsync(user);

        return (true, "Subscription claim removed");
    }






}
