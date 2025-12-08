using AFHP_NewsSite.Models.DTOs;
using AFHP_NewsSite.Services.API;
using AFHP_NewsSite.ViewModels.API;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.IdentityModel.Tokens;

namespace AFHP_NewsSite.Controllers
{
    public class CurrencyController : Controller
    {
        private const string BASECURRENCY = "SEK";
        private List<string> CURRENCIES = new List<string> { "EUR", "USD", "GBP", "JPY", "CNY" };

        private readonly ICurrencyService _currencyService;
        private readonly ICurrencyHistoryService _currencyHistoryService;
        public CurrencyController(
            ICurrencyService currencyService,
            ICurrencyHistoryService currencyHistoryService
        )
        {
            _currencyService = currencyService;
            _currencyHistoryService = currencyHistoryService;
        }

        [HttpGet]
        public IActionResult Currency()
        {
            string selectedBaseCurrency = BASECURRENCY;
            string? selectedCurrency = null;

            var allCurrencies = _currencyService.GetAllCurrencies();
            ViewBag.BaseCurrencyList = allCurrencies
                .Select(c => new SelectListItem(c.ToString(), c.Code, selectedBaseCurrency == c.Code)).ToList();
            ViewBag.CurrencyList = allCurrencies
                .Select(c => new SelectListItem(c.ToString(), c.Code, selectedCurrency == c.Code)).ToList();
            ViewBag.DisplayChart = false;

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
            ViewBag.DisplayChart = false;

            if (ModelState.IsValid)
            {
                currencyVM.Amount = Math.Abs(currencyVM.Amount); 

                var baseCurrency = currencyVM.SelectedBaseCurrency != null ? currencyVM.SelectedBaseCurrency : BASECURRENCY;

                var currencies = currencyVM.SelectedCurrency != null ? new List<string> { currencyVM.SelectedCurrency } : CURRENCIES;
                currencies.Remove(baseCurrency);

                if (currencies.Count == 0)
                {
                    ModelState.AddModelError(string.Empty, "Pick two different currencies!");

                    return View(currencyVM);
                }

                var result = await _currencyService.Convert(baseCurrency, currencies, currencyVM.Amount);

                if (result.error != null)
                    ModelState.AddModelError(string.Empty, result.error);
                else
                {
                    var displayChart = baseCurrency == BASECURRENCY && (currencies.Count > 1 || CURRENCIES.Contains(currencyVM.SelectedCurrency!));
                    var displayInvertedChart = CURRENCIES.Contains(baseCurrency) && currencyVM.SelectedCurrency == BASECURRENCY;
                    ViewBag.DisplayChart = displayChart || displayInvertedChart;
                }

                return View(result);
            }

            return View(currencyVM);
        }

        [HttpPost]
        public async Task<IActionResult> CurrencyByMonth([FromBody] CurrencyDTO input)
        {
            var dto = new CurrencyHistoryDTO();

            var currency = input.currency;
            var year = input.year;
            var month = input.month;

            if (!currency.IsNullOrEmpty() && year != null && month != null) {
                // Javascript Jan = 0, C# Jan = 1;
                dto = await _currencyHistoryService.GetCurrencyHistoryByMonthAsync(BASECURRENCY, currency!, (int) year, (int) month + 1);
            }

            return Json(new
            {
                labels = dto.Labels,
                data = dto.Data,
            });
        }

        public async Task<IActionResult> CurrencyByTimespan([FromBody] CurrencyDTO input)
        {
            var dto = new CurrencyHistoryDTO();

            var baseCurrency = input.baseCurrency;
            var currency = input.currency;
            var months = input.months;
            // TODO: var amount = input.Amount;

            if (!baseCurrency.IsNullOrEmpty() && !currency.IsNullOrEmpty() && months != null && months >= 1 && months <= 12)
            {
                var hasHistoryData =
                    (baseCurrency == BASECURRENCY && CURRENCIES.Contains(currency!)) ||
                    (currency == BASECURRENCY && CURRENCIES.Contains(baseCurrency!));

                if (hasHistoryData)
                {
                    var invert = currency == BASECURRENCY;
                    dto = await _currencyHistoryService.GetCurrencyHistoryByTimespanAsync(baseCurrency!, currency!, (int)months, invert);
                }
            }

            return Json(new
            {
                labels = dto.Labels,
                data = dto.Data,
            });
        }
    }
}
