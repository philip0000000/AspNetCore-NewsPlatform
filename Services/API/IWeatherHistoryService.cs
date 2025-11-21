namespace AFHP_NewsSite.Services.API
{
    using AFHP_NewsSite.ViewModels.API;
    using AFHP_NewsSite.Models.Tables;

    public interface IWeatherHistoryService
    {
        Task EnsureTableAsync();
        Task AddSnapshotAsync(string city, WeatherDto dto);
        Task<IReadOnlyList<WeatherHistoryEntity>> GetHistoryAsync(string city, DateTime from, DateTime to);
    }
}
