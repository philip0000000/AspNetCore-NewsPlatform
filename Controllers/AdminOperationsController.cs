using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    public class AdminOperationsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
