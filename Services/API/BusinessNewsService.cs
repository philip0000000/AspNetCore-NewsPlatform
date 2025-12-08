using AFHP_NewsSite.Models.Config;
using AFHP_NewsSite.Models.DTOs;
using AFHP_NewsSite.ViewModels.API;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace AFHP_NewsSite.Services.API
{
    public class BusinessNewsService : IBusinessNewsService
    {
        private readonly HttpClient _http;
        private readonly BusinessNewsConfig _cfg;

        public BusinessNewsService(HttpClient httpClient, IOptions<BusinessNewsConfig> cfg)
        {
            _http = httpClient;
            _cfg = cfg.Value;              // read settings from appsettings.json
        }

        public async Task<BusinessNewsVM> GetNewsAsync()
        {
            var vm = new BusinessNewsVM(); // view model for the page

            // build the request URL from config values
            var url =
                $"{_cfg.BaseUrl}?section={_cfg.Section}&api-key={_cfg.ApiKey}&show-fields={_cfg.Fields}";

            try
            {
                // Load JSON from the external API
                var json = await _http.GetStringAsync(url);

                // Convert JSON into our DTO structure
                var data = JsonSerializer.Deserialize<GuardianNewsResponse>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (data?.response?.results == null)
                {
                    vm.Error = "No news found.";
                    return vm;
                }

                // Map API result to our view model list
                vm.Items = data.response.results.Select(r => new BusinessNewsItemVM
                {
                    Title = r.webTitle,
                    Summary = r.fields?.trailText ?? "",
                    Url = r.webUrl,
                    Published = r.webPublicationDate
                }).ToList();

                // Limit output to max 5 news items
                vm.Items = vm.Items.Take(5).ToList();
            }
            catch
            {
                vm.Error = "Could not load news."; // simple error message for UI
            }

            return vm;
        }
    }
}
