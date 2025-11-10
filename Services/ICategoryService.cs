//using AFHP_NewsSite.Models;
//using AFHP_NewsSite.ViewModels;

//namespace AFHP_NewsSite.Services
//{
//    public interface ICategoryService
//    {
//        IEnumerable<Category> GetAllCategories();

//        Task<bool> ExistsCategoryAsync(int id);
//    }
//}
using AFHP_NewsSite.Models;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Categories;

public interface ICategoryService
{
    IEnumerable<Category> GetAllCategories(); //Existing method
    Task<bool> ExistsCategoryAsync(int id);//Existing method
    IQueryable<Category> GetCategories();
    Task<PagedResultVM<CategoryListItemVM>> GetCategoriesAsync(CategoryListFilterVM filter);
    Task<(bool Success, int? CategoryId, string Message)> CreateAsync(CategoryCreateVM model);
    Task<CategoryEditVM?> GetForEditAsync(int id);
    Task<(bool Success, string Message)> UpdateAsync(CategoryEditVM model);
    Task<(bool Success, string Message)> SoftDeleteAsync(int id);
    Task<(bool Success, string Message)> RestoreAsync(int id);
    Task<CategoryDetailsVM?> GetDetailsAsync(int id, int pageNumber, int pageSize);
}
