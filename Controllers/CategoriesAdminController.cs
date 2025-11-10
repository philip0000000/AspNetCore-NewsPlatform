using AFHP_NewsSite.Services;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CategoriesAdminController : Controller
    {
        private readonly ICategoryService _categoryService;
        private readonly ILogger<CategoriesAdminController> _logger;

        public CategoriesAdminController(ICategoryService categoryService, ILogger<CategoriesAdminController> logger)
        {
            _categoryService = categoryService;
            _logger = logger;
        }        
        public IActionResult Index(CategoryListFilterVM filter)
        {
            // Start with IQueryable<Category>
            var query = _categoryService.GetCategories();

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

            // Pagination
            var totalCount = query.Count();
            var pageSize = filter.PageSize > 0 ? filter.PageSize : 10;
            var pageNumber = filter.PageNumber > 0 ? filter.PageNumber : 1;

            // Projection with ArticleCount
            var pagedItems = query
                .OrderBy(c => c.Name)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new CategoryListItemVM
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description, // Added Description field
                    IsActive = c.IsActive,
                    ArticleCount = c.Articles.Count() 
                })
                .ToList();

            var result = new PagedResultVM<CategoryListItemVM>
            {
                Items = pagedItems,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            ViewBag.Filter = filter;
            return View(result);
        }

        // GET: /CategoriesAdmin/Create
        public IActionResult Create() => View(new CategoryCreateVM());

        // POST: /CategoriesAdmin/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryCreateVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _categoryService.CreateAsync(model);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        // GET: /CategoriesAdmin/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _categoryService.GetForEditAsync(id);
            if (category == null)
            {
                TempData["Error"] = "Category not found.";
                return RedirectToAction(nameof(Index));
            }
            return View(category);
        }

        // POST: /CategoriesAdmin/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CategoryEditVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _categoryService.UpdateAsync(model);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        // GET: /CategoriesAdmin/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var category = await _categoryService.GetDetailsAsync(id, 1, 10);
            if (category == null)
            {
                TempData["Error"] = "Category not found.";
                return RedirectToAction(nameof(Index));
            }
            return View(category);
        }

        // POST: /CategoriesAdmin/SoftDelete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoftDelete(int id)
        {
            var result = await _categoryService.SoftDeleteAsync(id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        // POST: /CategoriesAdmin/Restore/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            var result = await _categoryService.RestoreAsync(id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }
    }
}
