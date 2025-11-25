//using Microsoft.AspNetCore.Http;
//using Microsoft.AspNetCore.Mvc;

//namespace AFHP_NewsSite.Controllers
//{
//    using AFHP_NewsSite.Services.API;
//    using AFHP_NewsSite.ViewModels.API;
//    using Microsoft.AspNetCore.Mvc;

//    [Route("api/[controller]")]
//    [ApiController]
//    public class WeatherStorageController : Controller
//    {
//        private readonly IWeatherHistoryService _historyService;

//        public WeatherStorageController(IWeatherHistoryService historyService)
//        {
//            _historyService = historyService;
//        }

//        [HttpPost("snapshot")]
//        public async Task<IActionResult> SaveSnapshot([FromBody] WeatherDto dto)
//        {
//            await _historyService.EnsureTableAsync();
//            await _historyService.AddSnapshotAsync(dto.City, dto);
//            return Ok("Snapshot saved.");
//        }

//        [HttpGet("history/{city}")]
//        public async Task<IActionResult> History(string city, int days = 7)
//        {
//            var to = DateTime.UtcNow;
//            var from = to.AddDays(-days);
//            var data = await _historyService.GetHistoryAsync(city, from, to);

//            var vm = new
//            {
//                City = city,
//                Labels = data.Select(d => d.CreatedUtc.ToString("yyyy-MM-dd HH")).ToArray(),
//                TemperatureC = data.Select(d => d.TemperatureC).ToArray(),
//                Humidity = data.Select(d => d.Humidity).ToArray(),
//                WindSpeed = data.Select(d => d.WindSpeed).ToArray()
//            };

//            return Ok(vm);
//        }

//        [HttpGet("historyview/{city}")]
//        public IActionResult HistoryView(string city)
//        {
//            ViewBag.City = city;
//            return View("History");
//        }




//    }
//}

//NEW CODE BELOW
using Microsoft.AspNetCore.Mvc;
using AFHP_NewsSite.Services.API;
using AFHP_NewsSite.ViewModels.API;

namespace AFHP_NewsSite.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class WeatherStorageController : Controller
    {
        private readonly IWeatherHistoryService _historyService;

        // Allowed cities list
        private static readonly string[] AllowedCities =
            { "Stockholm", "New York", "Tokyo", "Sydney", "Cape Town" };

        public WeatherStorageController(IWeatherHistoryService historyService)
        {
            _historyService = historyService ?? throw new ArgumentNullException(nameof(historyService));
        }

        [HttpPost("snapshot")]
        public async Task<IActionResult> SaveSnapshot([FromBody] WeatherDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.City))
                return BadRequest("Invalid weather snapshot data.");

            await _historyService.EnsureTableAsync();
            await _historyService.AddSnapshotAsync(dto.City.Trim(), dto);

            return Ok("Snapshot saved.");
        }

        [HttpGet("history/{city}")]
        public async Task<IActionResult> History(string city, int days = 7)
        {
            if (string.IsNullOrWhiteSpace(city))
                return BadRequest("City name is required.");

            if (!AllowedCities.Contains(city))
                return Forbid($"Historical data is only available for: {string.Join(", ", AllowedCities)}");

            var to = DateTime.UtcNow;
            var from = to.AddDays(-days);

            var data = await _historyService.GetHistoryAsync(city.Trim(), from, to);

            if (data == null || !data.Any())
                return NotFound($"No historical data found for {city}.");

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
            if (string.IsNullOrWhiteSpace(city))
                return BadRequest("City name is required.");

            if (!AllowedCities.Contains(city))
                return Forbid($"Historical view is only available for: {string.Join(", ", AllowedCities)}");

            ViewBag.City = city.Trim();
            return View("History");
        }
    }
}


