using AFHP_NewsSite.ViewModels.API;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AFHP_NewsSite.Components
{
    public class WeatherViewComponent : ViewComponent
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public WeatherViewComponent(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            string url = "https://weatherapi.dreammaker-it.se/Forecast?city=Stockholm&lang=en";
            var client = _httpClientFactory.CreateClient();
            var response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
                return Content("Weather API request failed.");

            var json = await response.Content.ReadAsStringAsync();
            var weatherData = JsonSerializer.Deserialize<WeatherForecastViewModel>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return View(weatherData); // looks for Views/Shared/Components/Weather/Default.cshtml
        }
    }

}
