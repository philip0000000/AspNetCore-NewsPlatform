using AFHP_NewsSite.ViewModels;

namespace AFHP_NewsSite.Services
{
    public interface ICurrencyService
    {
        Task<CurrencyVM> Convert(string baseCurrency, List<string> currencies, decimal amount = 1);

        List<CurrencyInfo> GetAllCurrencies();
    }
}
