//using AFHP_NewsSite.Data;
//using AFHP_NewsSite.Models;
//using Microsoft.EntityFrameworkCore;

//namespace AFHP_NewsSite.Services
//{
//    public class CategoryService : ICategoryService
//    {
//        private readonly ApplicationDbContext _context;

//        public CategoryService(ApplicationDbContext context)
//        {
//            _context = context;
//        }

//        public IEnumerable<Category> GetAllCategories() =>
//            _context.Categories;

//        public async Task<bool> ExistsCategoryAsync(int id) =>
//           await _context.Categories.AnyAsync(c => c.Id == id);
//    }
//}
using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Categories;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CategoryService> _logger;

        public CategoryService(ApplicationDbContext context, ILogger<CategoryService> logger)
        {
            _context = context;
            _logger = logger;
        }

        
        public IEnumerable<Category> GetAllCategories() => // Existing methods
            _context.Categories;
       
        public async Task<bool> ExistsCategoryAsync(int id) => // Existing methods
            await _context.Categories.AnyAsync(c => c.Id == id);

        public IQueryable<Category> GetCategories()
        {
            return _context.Categories.Include(c => c.Articles);
        }

        // Keep this for async scenarios where you want the service to handle everything
        public async Task<PagedResultVM<CategoryListItemVM>> GetCategoriesAsync(CategoryListFilterVM filter)
        {
            var query = _context.Categories.AsQueryable();

            // Filtering
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var search = filter.Search.ToLower();
                query = query.Where(c => c.Name.ToLower().Contains(search));
            }

            if (filter.IsActive.HasValue)
            {
                query = query.Where(c => c.IsActive == filter.IsActive.Value);
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderBy(c => c.Name)
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(c => new CategoryListItemVM
                {
                    Id = c.Id,
                    Name = c.Name,
                    IsActive = c.IsActive,
                    ArticleCount = c.Articles.Count()
                })
                .ToListAsync();

            return new PagedResultVM<CategoryListItemVM>
            {
                Items = items,
                TotalCount = total,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize
            };
        }

        public async Task<(bool Success, int? CategoryId, string Message)> CreateAsync(CategoryCreateVM model)
        {
            try
            {
                var category = new Category
                {
                    Name = model.Name,
                    IsActive = model.IsActive
                };

                _context.Categories.Add(category);
                await _context.SaveChangesAsync();

                return (true, category.Id, "Category created successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating category");
                return (false, null, "An error occurred while creating the category.");
            }
        }

        public async Task<CategoryEditVM?> GetForEditAsync(int id)
        {
            return await _context.Categories
                .Where(c => c.Id == id)
                .Select(c => new CategoryEditVM
                {
                    Id = c.Id,
                    Name = c.Name,
                    IsActive = c.IsActive
                })
                .FirstOrDefaultAsync();
        }

        public async Task<(bool Success, string Message)> UpdateAsync(CategoryEditVM model)
        {
            var category = await _context.Categories.FindAsync(model.Id);
            if (category == null) return (false, "Category not found.");

            try
            {
                category.Name = model.Name;
                category.IsActive = model.IsActive;

                _context.Categories.Update(category);
                await _context.SaveChangesAsync();

                return (true, "Category updated successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating category");
                return (false, "An error occurred while updating the category.");
            }
        }

        public async Task<(bool Success, string Message)> SoftDeleteAsync(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return (false, "Category not found.");

            try
            {
                category.IsActive = false;
                _context.Categories.Update(category);
                await _context.SaveChangesAsync();

                return (true, "Category deactivated successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error soft deleting category");
                return (false, "An error occurred while deactivating the category.");
            }
        }

        public async Task<(bool Success, string Message)> RestoreAsync(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return (false, "Category not found.");

            try
            {
                category.IsActive = true;
                _context.Categories.Update(category);
                await _context.SaveChangesAsync();

                return (true, "Category restored successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring category");
                return (false, "An error occurred while restoring the category.");
            }
        }

        public async Task<CategoryDetailsVM?> GetDetailsAsync(int id, int pageNumber, int pageSize)
        {
            return await _context.Categories
                .Where(c => c.Id == id)
                .Select(c => new CategoryDetailsVM
                {
                    Id = c.Id,
                    Name = c.Name,
                    IsActive = c.IsActive,
                    ArticleCount = c.Articles.Count
                })
                .FirstOrDefaultAsync();
        }
    }
}
