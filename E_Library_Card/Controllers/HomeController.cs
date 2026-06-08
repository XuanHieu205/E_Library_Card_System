using System.Diagnostics;
using E_Library_Card.Models;
using Microsoft.AspNetCore.Mvc;

namespace E_Library_Card.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            // Ki?m tra: N?u ?ã ??ng nh?p -> Chuy?n h??ng sang trang xem th?
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("MyCard", "Card");
            }
            // N?u ch?a ??ng nh?p -> Hi?n th? trang gi?i thi?u (Landing Page)
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
