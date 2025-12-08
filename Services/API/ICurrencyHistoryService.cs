
using AFHP_NewsSite.Models.DTOs;

namespace AFHP_NewsSite.Services.API
{
    public interface ICurrencyHistoryService
    {
        Task<CurrencyHistoryDTO> GetCurrencyHistoryByMonthAsync(string baseCurrency, string currency, int year, int month);

        Task<CurrencyHistoryDTO> GetCurrencyHistoryByTimespanAsync(string baseCurrency, string currency, int months, bool invert);
    }
}
