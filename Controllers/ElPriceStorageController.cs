using AFHP_NewsSite.Services;
using AFHP_NewsSite.ViewModels.API;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    [Route("elpricehistory")]
    public class ElPriceHistoryController : Controller
    {
        private readonly IElPriceHistoryService _historyService;

        public ElPriceHistoryController(IElPriceHistoryService historyService)
        {
            _historyService = historyService;
        }

        // -----------------------
        // HTML VIEW
        // -----------------------
        [HttpGet("")]
        public async Task<IActionResult> Index(int count = 50)
        {
            var snapshots = await _historyService.GetLatestSnapshotsAsync(count);
            return View(snapshots);
        }

        // -----------------------
        // API ENDPOINTS
        // -----------------------
        [HttpPost("api/add")]
        public async Task<IActionResult> AddSnapshot([FromBody] ElPriceViewModel dto)
        {
            if (dto == null)
                return BadRequest("DTO cannot be null");

            await _historyService.AddSnapshotAsync(dto);
            return Ok(new { Message = "Snapshot added successfully" });
        }

        [HttpGet("api/latest")]
        public async Task<IActionResult> GetLatestSnapshots([FromQuery] int count = 10)
        {
            var snapshots = await _historyService.GetLatestSnapshotsAsync(count);
            return Ok(snapshots);
        }

        [HttpGet("api/bydate")]
        public async Task<IActionResult> GetSnapshotsByDate([FromQuery] string date)
        {
            if (string.IsNullOrEmpty(date))
                return BadRequest("Date query parameter is required");

            var snapshots = await _historyService.GetSnapshotsByDateAsync(date);
            return Ok(snapshots);
        }
    }
}
