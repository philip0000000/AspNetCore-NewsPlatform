using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Claims;
using ASPNETCoreIdentityDemo.ViewModels.Claims;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Services.Claims_Roles
{
    /// <summary>
    /// Application service for managing ClaimMasters.
    /// Encapsulates query logic (search, filter, paging) and CRUD with soft delete.
    /// </summary>
    public class ClaimsService : IClaimsService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ClaimsService> _logger;
        private const int MaxPageSize = 100;

        public ClaimsService(ApplicationDbContext context, ILogger<ClaimsService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<PagedResultVM<ClaimListItemVM>> GetPagedClaimsAsync(
            string? search, string? category, int pageNumber, int pageSize)
        {
            try
            {
                pageNumber = Math.Max(1, pageNumber);
                pageSize = Math.Clamp(pageSize <= 0 ? 10 : pageSize, 1, MaxPageSize);

                var query = _context.ClaimMasters.AsNoTracking().AsQueryable();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    search = search.Trim();
                    query = query.Where(c =>
                        c.ClaimType.Contains(search) ||
                        c.ClaimValue.Contains(search) ||
                        c.Description != null && c.Description.Contains(search));
                }

                if (!string.IsNullOrWhiteSpace(category))
                {
                    category = category.Trim();
                    query = query.Where(c => c.Category == category);
                }

                var totalCount = await query.CountAsync();

                var claims = await query
                    .OrderBy(c => c.ClaimType)
                    .ThenBy(c => c.ClaimValue)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Select(c => new ClaimListItemVM
                    {
                        Id = c.Id,
                        ClaimType = c.ClaimType,
                        ClaimValue = c.ClaimValue,
                        Category = c.Category,
                        Description = c.Description,
                        IsActive = c.IsActive
                    })
                    .ToListAsync();

                return new PagedResultVM<ClaimListItemVM>
                {
                    Items = claims,
                    TotalCount = totalCount,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching paged claims (search: {Search}, category: {Category})", search, category);
                return new PagedResultVM<ClaimListItemVM>
                {
                    Items = Array.Empty<ClaimListItemVM>(),
                    TotalCount = 0,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }
        }

        public async Task<ClaimEditVM?> GetClaimByIdAsync(Guid id)
        {
            try
            {
                return await _context.ClaimMasters
                    .AsNoTracking()
                    .Where(c => c.Id == id)
                    .Select(c => new ClaimEditVM
                    {
                        Id = c.Id,
                        ClaimType = c.ClaimType,
                        ClaimValue = c.ClaimValue,
                        Category = c.Category,
                        Description = c.Description,
                        IsActive = c.IsActive
                    })
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching claim by Id {Id}", id);
                return null;
            }
        }

        public async Task<(bool Success, string Message)> CreateClaimAsync(ClaimEditVM model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.ClaimType) || string.IsNullOrWhiteSpace(model.ClaimValue))
                    return (false, "Claim Type and Claim Value are required.");

                var type = model.ClaimType.Trim();
                var value = model.ClaimValue.Trim();
                var category = model.Category?.Trim();

                bool exists = await _context.ClaimMasters
                    .AnyAsync(c => c.ClaimType == type && c.ClaimValue == value && c.Category == category);

                if (exists)
                    return (false, "A claim with the same type, value, and category already exists.");

                var claim = new ClaimMaster
                {
                    Id = Guid.NewGuid(),
                    ClaimType = type,
                    ClaimValue = value,
                    Category = category!,
                    Description = model.Description?.Trim(),
                    IsActive = true,
                    CreatedOn = DateTime.UtcNow,
                    ModifiedOn = DateTime.UtcNow
                };

                _context.ClaimMasters.Add(claim);
                await _context.SaveChangesAsync();
                return (true, "Claim created successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating claim (Type: {Type}, Value: {Value}, Category: {Category})",
                    model.ClaimType, model.ClaimValue, model.Category);
                return (false, "An error occurred while creating the claim.");
            }
        }

        public async Task<(bool Success, string Message)> UpdateClaimAsync(ClaimEditVM model)
        {
            try
            {
                if (model.Id == Guid.Empty)
                    return (false, "Invalid claim identifier.");

                var claim = await _context.ClaimMasters.FindAsync(model.Id);
                if (claim == null)
                    return (false, "Claim not found.");

                if (string.IsNullOrWhiteSpace(model.ClaimType) || string.IsNullOrWhiteSpace(model.ClaimValue))
                    return (false, "Claim Type and Claim Value are required.");

                var type = model.ClaimType.Trim();
                var value = model.ClaimValue.Trim();
                var category = model.Category?.Trim();

                bool duplicateExists = await _context.ClaimMasters
                    .AnyAsync(c => c.Id != model.Id && c.ClaimType == type && c.ClaimValue == value && c.Category == category);

                if (duplicateExists)
                    return (false, "Another claim with the same type, value, and category already exists.");

                claim.ClaimType = type;
                claim.ClaimValue = value;
                claim.Category = category!;
                claim.Description = model.Description?.Trim();
                claim.IsActive = model.IsActive;
                claim.ModifiedOn = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                return (true, "Claim updated successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating claim Id {Id}", model.Id);
                return (false, "An error occurred while updating the claim.");
            }
        }

        
        public async Task<bool> SoftDeleteClaimAsync(Guid id)
        {
            var claim = await _context.ClaimMasters.FindAsync(id);
            if (claim == null) return false;

            if (!claim.IsActive) return true; // already inactive

            claim.IsActive = false;
            claim.ModifiedOn = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<ClaimDetailsVM?> GetClaimDetailsAsync(Guid id)
        {
            try
            {
                return await _context.ClaimMasters
                    .AsNoTracking()
                    .Where(c => c.Id == id)
                    .Select(c => new ClaimDetailsVM
                    {
                        Id = c.Id,
                        ClaimType = c.ClaimType,
                        ClaimValue = c.ClaimValue,
                        Category = c.Category,
                        Description = c.Description,
                        IsActive = c.IsActive,
                        CreatedOn = c.CreatedOn,
                        ModifiedOn = c.ModifiedOn
                    })
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching claim details for Id {Id}", id);
                return null;
            }
        }


    }
}
