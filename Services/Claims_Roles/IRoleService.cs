using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Roles;
using Microsoft.AspNetCore.Identity;
using static AFHP_NewsSite.ViewModels.Roles.RoleCreateVM;

namespace AFHP_NewsSite.Services.Claims_Roles
{    
    public interface IRoleService
    {
        Task<PagedResultVM<RoleListItemVM>> GetRolesAsync(RoleListFilterVM filter);
        Task<List<string>> GetAllRolesAsync();
        Task<(IdentityResult Result, string? RoleId)> CreateAsync(RoleCreateVM model);
        Task<RoleEditVM?> GetForEditAsync(string id);
        Task<IdentityResult> UpdateAsync(RoleEditVM model);

        // Soft delete instead of hard delete
        Task<IdentityResult> SoftDeleteAsync(string id);

        // Optional: restore a previously soft-deleted role
        Task<IdentityResult> RestoreAsync(string id);

        Task<RoleDetailsVM?> GetDetailsAsync(string id, int pageNumber, int pageSize);

        //New methods for Role Claims Management
        Task<RoleClaimsEditVM?> GetClaimsForEditAsync(string roleId);
        Task<IdentityResult> UpdateClaimsAsync(string roleId, IEnumerable<Guid> selectedClaimIds);

        

    }


}

