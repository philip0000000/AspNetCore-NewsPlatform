using AFHP_NewsSite.Models;

namespace AFHP_NewsSite.Services
{
    public interface ICategoryService
    {
        IEnumerable<Category> GetAllCategories();

        Task<bool> ExistsCategoryAsync(int id);
    }
}
