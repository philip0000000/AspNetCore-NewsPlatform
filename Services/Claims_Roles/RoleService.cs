using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Roles;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

namespace AFHP_NewsSite.Services.Claims_Roles
{
    public class RoleService : IRoleService
    {
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public RoleService(RoleManager<ApplicationRole> roleManager, ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
        {
            _roleManager = roleManager;
            _context = dbContext;
            _userManager = userManager;
        }

        //public async Task<PagedResultVM<RoleListItemVM>> GetRolesAsync(RoleListFilterVM filter)
        //{
        //    var query = _roleManager.Roles.AsNoTracking();
        //    var claims = _context.Set<IdentityRoleClaim<string>>() //Added
        //        .AsNoTracking()
        //        .Where(rc => rc.RoleId == rc.RoleId);

        //    if (!string.IsNullOrWhiteSpace(filter.Search))
        //    {
        //        var s = filter.Search.Trim();
        //        query = query.Where(r => r.Name!.Contains(s) || (r.Description ?? "").Contains(s));
        //    }

        //    if (filter.IsActive.HasValue)
        //        query = query.Where(r => r.IsActive == filter.IsActive.Value);

        //    var total = await query.CountAsync();

        //    var items = await query
        //        .OrderBy(r => r.Name)
        //        .Skip((filter.PageNumber - 1) * filter.PageSize)
        //        .Take(filter.PageSize)
        //        .Select(r => new RoleListItemVM
        //        {
        //            Id = r.Id,
        //            Name = r.Name!,
        //            Description = r.Description,
        //            IsActive = r.IsActive,
        //            CreatedOn = r.CreatedOn,
        //            Claims = claims.Select(c => c.ClaimValue).ToList()//Added
        //        })
        //        .ToListAsync();

        //    return new PagedResultVM<RoleListItemVM>
        //    {
        //        Items = items,
        //        TotalCount = total,
        //        PageNumber = filter.PageNumber,
        //        PageSize = filter.PageSize
        //    };
        //}

        public async Task<PagedResultVM<RoleListItemVM>> GetRolesAsync(RoleListFilterVM filter)
        {
            var query = _roleManager.Roles.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var s = filter.Search.Trim();
                query = query.Where(r => r.Name!.Contains(s) || (r.Description ?? "").Contains(s));
            }

            if (filter.IsActive.HasValue)
                query = query.Where(r => r.IsActive == filter.IsActive.Value);

            var total = await query.CountAsync();

            var roles = await query
                .OrderBy(r => r.Name)
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var items = new List<RoleListItemVM>();

            foreach (var role in roles)
            {
                var roleClaims = await _roleManager.GetClaimsAsync(role);

                items.Add(new RoleListItemVM
                {
                    Id = role.Id,
                    Name = role.Name!,
                    Description = role.Description,
                    IsActive = role.IsActive,
                    CreatedOn = role.CreatedOn,
                    Claims = roleClaims.Select(c => c.Value).ToList()
                });
            }

            return new PagedResultVM<RoleListItemVM>
            {
                Items = items,
                TotalCount = total,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize
            };
        }

        public async Task<List<string>> GetAllRolesAsync()
        {
            var roles = await _roleManager.Roles.AsNoTracking()
                .Where(r => r != null)
                .Select(r => r.Name!)
                .OrderBy(s => s)
                .ToListAsync();

            return roles;
        }

        public async Task<(IdentityResult Result, string? RoleId)> CreateAsync(RoleCreateVM model)
        {
            bool roleExists = await _roleManager.RoleExistsAsync(model.Name);
            if (roleExists)
            {
                return (IdentityResult.Failed(new IdentityError { Description = "Role name already exists." }), null);
            }

            var role = new ApplicationRole
            {
                Name = model.Name.Trim(),
                NormalizedName = model.Name.Trim().ToUpperInvariant(),
                Description = model.Description?.Trim(),
                IsActive = model.IsActive,
                CreatedOn = DateTime.UtcNow,
                ModifiedOn = DateTime.UtcNow
            };

            var result = await _roleManager.CreateAsync(role);
            return (result, result.Succeeded ? role.Id : null);
        }

        public async Task<RoleEditVM?> GetForEditAsync(string id)
        {
            var role = await _roleManager.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (role == null)
                return null;

            return new RoleEditVM
            {
                Id = role.Id,
                Name = role.Name ?? string.Empty,
                Description = role.Description,
                IsActive = role.IsActive,
                ConcurrencyStamp = role.ConcurrencyStamp
            };
        }

        public async Task<IdentityResult> UpdateAsync(RoleEditVM model)
        {
            var role = await _roleManager.FindByIdAsync(model.Id);
            if (role == null)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "NotFound",
                    Description = "Role not found."
                });
            }

            if (!string.Equals(role.ConcurrencyStamp, model.ConcurrencyStamp, StringComparison.Ordinal))
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "ConcurrencyFailure",
                    Description = "This role was modified by another user while you were editing. Please reload the page and try again."
                });
            }

            if (!string.Equals(role.Name, model.Name, StringComparison.Ordinal))
            {
                var dup = await _roleManager.FindByNameAsync(model.Name);
                if (dup != null && dup.Id != role.Id)
                {
                    return IdentityResult.Failed(new IdentityError
                    {
                        Code = "DuplicateRoleName",
                        Description = $"Another role already uses this name: {model.Name}"
                    });
                }
            }

            role.Name = model.Name.Trim();
            role.NormalizedName = role.Name.ToUpperInvariant();
            role.Description = model.Description;
            role.IsActive = model.IsActive;
            role.ModifiedOn = DateTime.UtcNow;

            return await _roleManager.UpdateAsync(role);
        }

        // Soft delete instead of hard delete
        public async Task<IdentityResult> SoftDeleteAsync(string id)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
                return IdentityResult.Failed(new IdentityError { Description = "Role not found." });

            var hasUsers = await _context.Set<IdentityUserRole<string>>()
                .AsNoTracking()
                .AnyAsync(ur => ur.RoleId == id);

            if (hasUsers)
                return IdentityResult.Failed(new IdentityError { Description = "Cannot deactivate a role that still has users. Remove users from the role first." });

            role.IsActive = false;
            role.ModifiedOn = DateTime.UtcNow;

            return await _roleManager.UpdateAsync(role);
        }

        // Optional: restore a soft-deleted role
        public async Task<IdentityResult> RestoreAsync(string id)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
                return IdentityResult.Failed(new IdentityError { Description = "Role not found." });

            role.IsActive = true;
            role.ModifiedOn = DateTime.UtcNow;

            return await _roleManager.UpdateAsync(role);
        }

        public async Task<RoleDetailsVM?> GetDetailsAsync(string id, int pageNumber, int pageSize)
        {
            var role = await _roleManager.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (role == null)
                return null;

            var usersQuery =
                from ur in _context.Set<IdentityUserRole<string>>().AsNoTracking()
                join u in _context.Set<ApplicationUser>().AsNoTracking()
                on ur.UserId equals u.Id
                where ur.RoleId == id
                select new UserInRoleVM
                {
                    Id = u.Id,
                    Email = u.Email!,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    IsActive = u.IsActive,
                    PhoneNumber = u.PhoneNumber
                };

            var total = await usersQuery.CountAsync();

            var users = await usersQuery
                .OrderBy(u => u.Email)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            //Added: fetch the role claims
            var claims = await _roleManager.GetClaimsAsync(role);
            var claimTexts = claims
                .OrderBy(c => c.Type).ThenBy(c => c.Value)
                .Select(c => $"{c.Type}: {c.Value}")
                .ToList();


            return new RoleDetailsVM
            {
                Id = role.Id,
                Name = role.Name ?? string.Empty,
                Description = role.Description,
                IsActive = role.IsActive,
                CreatedOn = role.CreatedOn,
                ModifiedOn = role.ModifiedOn,
                Claims = claimTexts, //Added
                Users = new PagedResultVM<UserInRoleVM>
                {
                    Items = users,
                    TotalCount = total,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                }
            };
        }

        
        public async Task<RoleClaimsEditVM?> GetClaimsForEditAsync(string roleId)
        {
            var role = await _roleManager.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == roleId);
            if (role == null) return null;

            // Allowed options: Active + (Role or Both) from ClaimMasters
            var allClaims = await _context.ClaimMasters.AsNoTracking()
                .Where(c => c.IsActive && (c.Category == "Role" || c.Category == "Both"))
                .OrderBy(c => c.ClaimType).ThenBy(c => c.ClaimValue)
                .ToListAsync();

            var current = await _roleManager.GetClaimsAsync(role);

            return new RoleClaimsEditVM
            {
                RoleId = role.Id,
                RoleName = role.Name ?? "",
                Claims = allClaims.Select(c => new RoleClaimCheckboxItem
                {
                    ClaimId = c.Id,
                    ClaimType = c.ClaimType,
                    ClaimValue = c.ClaimValue,
                    Category = c.Category,
                    Description = c.Description,
                    IsSelected = current.Any(rc => rc.Type == c.ClaimType && rc.Value == c.ClaimValue)
                }).ToList()
            };
        }

        public async Task<IdentityResult> UpdateClaimsAsync(string roleId, IEnumerable<Guid> selectedClaimIds)
        {
            var role = await _roleManager.FindByIdAsync(roleId.ToString());
            if (role == null)
                return IdentityResult.Failed(new IdentityError { Code = "RoleNotFound", Description = "Role not found." });

            // Only accept active Role/Both claims
            var allowed = await _context.ClaimMasters
                .Where(c => c.IsActive && (c.Category == "Role" || c.Category == "Both"))
                .ToListAsync();

            var selected = allowed.Where(c => selectedClaimIds.Contains(c.Id)).ToList();

            // Replace all current role claims (simple, matches user-claims flow)
            var current = await _roleManager.GetClaimsAsync(role);
            foreach (var c in current)
            {
                var rm = await _roleManager.RemoveClaimAsync(role, c);
                if (!rm.Succeeded) return rm;
            }

            foreach (var c in selected)
            {
                var add = await _roleManager.AddClaimAsync(role, new Claim(c.ClaimType, c.ClaimValue));
                if (!add.Succeeded) return add;
            }

            return IdentityResult.Success;
        }

       


    }
}
