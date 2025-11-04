using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.ViewModels.Subscription;
using Microsoft.EntityFrameworkCore;

public class SubscriptionService : ISubscriptionService
{
    private readonly ApplicationDbContext _context;

    public SubscriptionService(ApplicationDbContext context)
    {
        _context = context;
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
                IsActive = true,
                CreatedOn = null,
                UserCount = _context.Subscriptions.Count(sub => sub.SubscriptionType.Id == s.Id)
            })
            .ToListAsync();
    }

    // Get details for a single subscription
    public async Task<SubscriptionDetailsItemVM?> GetDetailsAsync(int id)
    {
        var s = await _context.SubscriptionTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (s == null) return null;

        return new SubscriptionDetailsItemVM
        {
            Id = s.Id,
            TypeName = s.TypeName,
            Description = s.Description,
            Price = s.Price,
            IsActive = true, // will be updated later
            CreatedOn = null,
            UserCount = _context.Subscriptions.Count(sub => sub.SubscriptionType.Id == s.Id)
        };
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
            Price = s.Price
        };
    }

    // Create new subscription
    public async Task<bool> CreateAsync(SubscriptionCreateVM model)
    {
        var entity = new SubscriptionType
        {
            TypeName = model.TypeName,
            Description = model.Description,
            Price = model.Price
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

        return await _context.SaveChangesAsync() > 0;
    }

    // Hard delete (for now)
    public async Task<bool> DeleteAsync(int id)
    {
        var subscription = await _context.SubscriptionTypes.FindAsync(id);
        if (subscription == null) return false;

        _context.SubscriptionTypes.Remove(subscription);
        return await _context.SaveChangesAsync() > 0;
    }
}
