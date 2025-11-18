namespace AFHP_NewsSite.Services
{
    public interface ICurrencyService
    {
        Task<ConvertCurrencyDto?> Convert(string baseCurrency, List<string> currencies);
    }
}
