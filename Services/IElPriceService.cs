namespace AFHP_NewsSite.Services
{
    public interface IElPriceService
    {
        Task<ElPriceViewModel> GetPricesAsync();
    }
}
