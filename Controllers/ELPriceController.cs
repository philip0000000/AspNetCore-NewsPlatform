using AFHP_NewsSite.Services;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    public class ELPriceController : Controller
    {
        private readonly ElPriceService _elPriceService;
        public ELPriceController(ElPriceService elPriceService)
        {
            _elPriceService = elPriceService;
        }
        public async Task<IActionResult> ElPrice()
        {
            var elPrices = await _elPriceService.GetPricesAsync();
            return View(elPrices);
        }
    }
}
