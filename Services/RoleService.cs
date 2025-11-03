//using AFHP_NewsSite.Data;
//using AFHP_NewsSite.Models;
//using AFHP_NewsSite.ViewModels;
//using AFHP_NewsSite.ViewModels.Roles;
//using Microsoft.AspNetCore.Identity;
//using Microsoft.EntityFrameworkCore;

//namespace AFHP_NewsSite.Services
//{
//    public class RoleService : IRoleService
//    {
//        private readonly RoleManager<ApplicationRole> _roleManager;
//        private readonly ApplicationDbContext _context;

//        public RoleService(RoleManager<ApplicationRole> roleManager, ApplicationDbContext dbContext)
//        {
//            _roleManager = roleManager;
//            _context = dbContext;
//        }

//        public async Task<PagedResultVM<RoleListItemVM>> GetRolesAsync(RoleListFilterVM filter)
//        {
//            var query = _roleManager.Roles.AsNoTracking();

//            if (!string.IsNullOrWhiteSpace(filter.Search))
//            {
//                var s = filter.Search.Trim();
//                query = query.Where(r => r.Name!.Contains(s) || (r.Description ?? "").Contains(s));
//            }

//            if (filter.IsActive.HasValue)
//                query = query.Where(r => r.IsActive == filter.IsActive.Value);

//            var total = await query.CountAsync();

//            var items = await query
//                .OrderBy(r => r.Name)
//                .Skip((filter.PageNumber - 1) * filter.PageSize)
//                .Take(filter.PageSize)
//                .Select(r => new RoleListItemVM
//                {
//                    Id = r.Id,
//                    Name = r.Name!,
//                    Description = r.Description,
//                    IsActive = r.IsActive,
//                    CreatedOn = r.CreatedOn
//                })
//                .ToListAsync();

//            return new PagedResultVM<RoleListItemVM>
//            {
//                Items = items,
//                TotalCount = total,
//                PageNumber = filter.PageNumber,
//                PageSize = filter.PageSize
//            };
//        }

//        public async Task<(IdentityResult Result, string? RoleId)> CreateAsync(RoleCreateVM model)
//        {
//            bool roleExists = await _roleManager.RoleExistsAsync(model.Name);
//            if (roleExists)
//            {
//                return (IdentityResult.Failed(new IdentityError { Description = "Role name already exists." }), null);
//            }

//            var role = new ApplicationRole
//            {
//                Name = model.Name.Trim(),
//                NormalizedName = model.Name.Trim().ToUpperInvariant(),
//                Description = model.Description?.Trim(),
//                IsActive = model.IsActive,
//                CreatedOn = DateTime.UtcNow,
//                ModifiedOn = DateTime.UtcNow
//            };

//            var result = await _roleManager.CreateAsync(role);
//            return (result, result.Succeeded ? role.Id : null);
//        }

//        public async Task<RoleEditVM?> GetForEditAsync(string id)
//        {
//            var role = await _roleManager.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
//            if (role == null)
//                return null;

//            return new RoleEditVM
//            {
//                Id = role.Id,
//                Name = role.Name ?? string.Empty,
//                Description = role.Description,
//                IsActive = role.IsActive,
//                ConcurrencyStamp = role.ConcurrencyStamp
//            };
//        }

//        public async Task<IdentityResult> UpdateAsync(RoleEditVM model)
//        {
//            var role = await _roleManager.FindByIdAsync(model.Id);
//            if (role == null)
//            {
//                return IdentityResult.Failed(new IdentityError
//                {
//                    Code = "NotFound",
//                    Description = "Role not found."
//                });
//            }

//            if (!string.Equals(role.ConcurrencyStamp, model.ConcurrencyStamp, StringComparison.Ordinal))
//            {
//                return IdentityResult.Failed(new IdentityError
//                {
//                    Code = "ConcurrencyFailure",
//                    Description = "This role was modified by another user while you were editing. Please reload the page and try again."
//                });
//            }

//            if (!string.Equals(role.Name, model.Name, StringComparison.Ordinal))
//            {
//                var dup = await _roleManager.FindByNameAsync(model.Name);
//                if (dup != null && dup.Id != role.Id)
//                {
//                    return IdentityResult.Failed(new IdentityError
//                    {
//                        Code = "DuplicateRoleName",
//                        Description = $"Another role already uses this name: {model.Name}"
//                    });
//                }
//            }

//            role.Name = model.Name.Trim();
//            role.NormalizedName = role.Name.ToUpperInvariant();
//            role.Description = model.Description;
//            role.IsActive = model.IsActive;
//            role.ModifiedOn = DateTime.UtcNow;

//            return await _roleManager.UpdateAsync(role);
//        }

//        public async Task<IdentityResult> DeleteAsync(string id)
//        {
//            var role = await _roleManager.FindByIdAsync(id);
//            if (role == null)
//                return IdentityResult.Failed(new IdentityError { Description = "Role not found." });

//            var hasUsers = await _context.Set<IdentityUserRole<string>>()
//                .AsNoTracking()
//                .AnyAsync(ur => ur.RoleId == id);

//            if (hasUsers)
//                return IdentityResult.Failed(new IdentityError { Description = "Cannot delete a role that still has users. Remove users from the role first." });

//            return await _roleManager.DeleteAsync(role);
//        }

//        public async Task<RoleDetailsVM?> GetDetailsAsync(string id, int pageNumber, int pageSize)
//        {
//            var role = await _roleManager.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
//            if (role == null)
//                return null;

//            var usersQuery =
//                from ur in _context.Set<IdentityUserRole<string>>().AsNoTracking()
//                join u in _context.Set<ApplicationUser>().AsNoTracking()
//                on ur.UserId equals u.Id
//                where ur.RoleId == id
//                select new UserInRoleVM
//                {
//                    Id = u.Id,
//                    Email = u.Email!,
//                    FirstName = u.FirstName,
//                    LastName = u.LastName,
//                    IsActive = u.IsActive,
//                    PhoneNumber = u.PhoneNumber
//                };

//            var total = await usersQuery.CountAsync();

//            var users = await usersQuery
//                .OrderBy(u => u.Email)
//                .Skip((pageNumber - 1) * pageSize)
//                .Take(pageSize)
//                .ToListAsync();

//            return new RoleDetailsVM
//            {
//                Id = role.Id,
//                Name = role.Name ?? string.Empty,
//                Description = role.Description,
//                IsActive = role.IsActive,
//                CreatedOn = role.CreatedOn,
//                ModifiedOn = role.ModifiedOn,
//                Users = new PagedResultVM<UserInRoleVM>
//                {
//                    Items = users,
//                    TotalCount = total,
//                    PageNumber = pageNumber,
//                    PageSize = pageSize
//                }
//            };
//        }
//    }
//}

using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Roles;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Services
{
    public class RoleService : IRoleService
    {
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly ApplicationDbContext _context;

        public RoleService(RoleManager<ApplicationRole> roleManager, ApplicationDbContext dbContext)
        {
            _roleManager = roleManager;
            _context = dbContext;
        }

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

            var items = await query
                .OrderBy(r => r.Name)
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(r => new RoleListItemVM
                {
                    Id = r.Id,
                    Name = r.Name!,
                    Description = r.Description,
                    IsActive = r.IsActive,
                    CreatedOn = r.CreatedOn
                })
                .ToListAsync();

            return new PagedResultVM<RoleListItemVM>
            {
                Items = items,
                TotalCount = total,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize
            };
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

            return new RoleDetailsVM
            {
                Id = role.Id,
                Name = role.Name ?? string.Empty,
                Description = role.Description,
                IsActive = role.IsActive,
                CreatedOn = role.CreatedOn,
                ModifiedOn = role.ModifiedOn,
                Users = new PagedResultVM<UserInRoleVM>
                {
                    Items = users,
                    TotalCount = total,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                }
            };
        }
    }
}
