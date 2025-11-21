using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    using AFHP_NewsSite.Services.API;
    using AFHP_NewsSite.ViewModels.API;
    using Microsoft.AspNetCore.Mvc;

    [Route("api/[controller]")]
    [ApiController]
    public class WeatherStorageController : Controller
    {
        private readonly IWeatherHistoryService _historyService;

        public WeatherStorageController(IWeatherHistoryService historyService)
        {
            _historyService = historyService;
        }

        [HttpPost("snapshot")]
        public async Task<IActionResult> SaveSnapshot([FromBody] WeatherDto dto)
        {
            await _historyService.EnsureTableAsync();
            await _historyService.AddSnapshotAsync(dto.City, dto);
            return Ok("Snapshot saved.");
        }

        [HttpGet("history/{city}")]
        public async Task<IActionResult> History(string city, int days = 7)
        {
            var to = DateTime.UtcNow;
            var from = to.AddDays(-days);
            var data = await _historyService.GetHistoryAsync(city, from, to);

            var vm = new
            {
                City = city,
                Labels = data.Select(d => d.CreatedUtc.ToString("yyyy-MM-dd HH")).ToArray(),
                TemperatureC = data.Select(d => d.TemperatureC).ToArray(),
                Humidity = data.Select(d => d.Humidity).ToArray(),
                WindSpeed = data.Select(d => d.WindSpeed).ToArray()
            };

            return Ok(vm);
        }

        [HttpGet("historyview/{city}")]
        public IActionResult HistoryView(string city)
        {
            ViewBag.City = city;
            return View("History");
        }

    }
}
