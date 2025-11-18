using AFHP_NewsSite.Services;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    public class CurrencyController : Controller
    {
        private readonly ICurrencyService _currencyService;
        public CurrencyController(ICurrencyService currencyService)
        {
            _currencyService = currencyService;
        }

        //[HttpGet]
        //public IActionResult Currency()
        //{
        //    return View();
        //}

        [HttpGet]
        public async Task<IActionResult> Currency(string from, string to)
        {
            //if (ModelState.IsValid)
            //{

            //}

            var result = await _currencyService.Convert("SEK", new List<string> { "EUR"} );

            return View();
        }
    }
}
