using AFHP_NewsSite.Services.API;
using AFHP_NewsSite.ViewModels.API;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AFHP_NewsSite.Controllers
{
    public class CurrencyController : Controller
    {
        private readonly ICurrencyService _currencyService;
        public CurrencyController(ICurrencyService currencyService)
        {
            _currencyService = currencyService;
        }

        [HttpGet]
        public IActionResult Currency()
        {
            string selectedBaseCurrency = "SEK";
            string? selectedCurrency = null;

            var allCurrencies = _currencyService.GetAllCurrencies();
            ViewBag.BaseCurrencyList = allCurrencies
                .Select(c => new SelectListItem(c.ToString(), c.Code, selectedBaseCurrency == c.Code)).ToList();
            ViewBag.CurrencyList = allCurrencies
                .Select(c => new SelectListItem(c.ToString(), c.Code, selectedCurrency == c.Code)).ToList();

            var viewModel = new CurrencyVM {
                SelectedBaseCurrency = selectedBaseCurrency
            };

            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> Currency(CurrencyVM currencyVM)
        {
            var allCurrencies = _currencyService.GetAllCurrencies();
            ViewBag.BaseCurrencyList = allCurrencies
                .Select(c => new SelectListItem(c.ToString(), c.Code, currencyVM.SelectedBaseCurrency == c.Code)).ToList();
            ViewBag.CurrencyList = allCurrencies
                .Select(c => new SelectListItem(c.ToString(), c.Code, currencyVM.SelectedCurrency == c.Code)).ToList();

            if (ModelState.IsValid)
            {
                currencyVM.Amount = Math.Abs(currencyVM.Amount); 

                var baseCurrency = currencyVM.SelectedBaseCurrency != null ? currencyVM.SelectedBaseCurrency : "SEK";

                var defaultCurrencies = new List<string> { "EUR", "USD", "GBP", "JPY", "CNY" };
                var currencies = currencyVM.SelectedCurrency != null ? new List<string> { currencyVM.SelectedCurrency } : defaultCurrencies;
                currencies.Remove(baseCurrency);

                if (currencies.Count == 0)
                {
                    ModelState.AddModelError(string.Empty, "Pick two different currencies!");

                    return View(currencyVM);
                }

                var result = await _currencyService.Convert(baseCurrency, currencies, currencyVM.Amount);

                if (result.error != null)
                    ModelState.AddModelError(string.Empty, result.error);

                return View(result);
            }

            return View(currencyVM);
        }
    }
}
