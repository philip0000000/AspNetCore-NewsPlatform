using Microsoft.AspNetCore.Mvc;
using AFHP_NewsSite.Models;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using AFHP_NewsSite.ViewModels.API;

namespace AFHP_NewsSite.Controllers
{
    public class WeatherController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public WeatherController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public IActionResult Weather()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> WeatherDetail(string city)
        {
            string url = $"https://weatherapi.dreammaker-it.se/Forecast?city={city}&lang=en";

            var client = _httpClientFactory.CreateClient();
            var response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
                return StatusCode((int)response.StatusCode, "Weather API request failed.");

            var json = await response.Content.ReadAsStringAsync();

            var weatherData = JsonSerializer.Deserialize<WeatherForecastViewModel>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return Json(weatherData);
        }





    }
}
