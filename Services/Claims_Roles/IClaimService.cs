using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Claims;
using ASPNETCoreIdentityDemo.ViewModels.Claims;


namespace AFHP_NewsSite.Services.Claims_Roles
{    
    
    public interface IClaimsService
    {
        Task<PagedResultVM<ClaimListItemVM>> GetPagedClaimsAsync(
            string? search, string? category, int pageNumber, int pageSize);

        Task<ClaimEditVM?> GetClaimByIdAsync(Guid id);

        // New: read-only details view
        Task<ClaimDetailsVM?> GetClaimDetailsAsync(Guid id);

        // Soft delete (mark as inactive instead of removing)
        Task<bool> SoftDeleteClaimAsync(Guid id);

        Task<(bool Success, string Message)> CreateClaimAsync(ClaimEditVM model);
        Task<(bool Success, string Message)> UpdateClaimAsync(ClaimEditVM model);
    }

}
