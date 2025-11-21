using AFHP_NewsSite.ViewModels.API;

namespace AFHP_NewsSite.Services.API
{
    public interface ICurrencyService
    {
        Task<CurrencyVM> Convert(string baseCurrency, List<string> currencies, decimal amount = 1);

        List<CurrencyInfo> GetAllCurrencies();
    }
}
