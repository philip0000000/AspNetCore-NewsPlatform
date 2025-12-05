using AFHP_NewsSite.ViewModels.API;

namespace AFHP_NewsSite.Services.API
{
    public interface IBusinessNewsService
    {
        Task<BusinessNewsVM> GetNewsAsync();
    }
}
