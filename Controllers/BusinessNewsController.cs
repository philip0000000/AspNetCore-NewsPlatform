using AFHP_NewsSite.Services.API;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    public class BusinessNewsController : Controller
    {
        private readonly IBusinessNewsService _newsService;

        public BusinessNewsController(IBusinessNewsService newsService)
        {
            _newsService = newsService;
        }

        public async Task<IActionResult> Index()
        {
            // Gets news data from the API and sends it to the view
            var vm = await _newsService.GetNewsAsync();
            return View(vm);
        }
    }
}
