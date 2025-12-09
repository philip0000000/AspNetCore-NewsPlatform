using AFHP_NewsSite.Services;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    public class ELPriceController : Controller
    {
        private readonly IElPriceService _elPriceService;
        public ELPriceController(IElPriceService elPriceService)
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
