using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly ApplicationDbContext _context;

        public CategoryService(ApplicationDbContext context)
        {
            _context = context;
        }

        public IEnumerable<Category> GetAllCategories() =>
            _context.Categories;

        public async Task<bool> ExistsCategoryAsync(int id) =>
           await _context.Categories.AnyAsync(c => c.Id == id);
    }
}
