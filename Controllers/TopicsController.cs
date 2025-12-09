using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    public class TopicsController : Controller
    {
        public IActionResult Ai() => View();
        public IActionResult Climate() => View();
        public IActionResult Finance() => View();
        public IActionResult Tech() => View();
    }
}
