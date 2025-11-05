using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.ViewModels.Subscription;
using Microsoft.EntityFrameworkCore;

public class SubscriptionService : ISubscriptionService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CategoryService> _logger;

    public SubscriptionService(ApplicationDbContext context, ILogger<CategoryService> logger)
    {
        _context = context;
        _logger = logger;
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


}
