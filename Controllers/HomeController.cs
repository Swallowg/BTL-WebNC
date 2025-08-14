using BTL_RENTING.Data;
using BTL_RENTING.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace BTL_RENTING.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }
        //Truy xuất da 6 trọ còn trống gần nhất để hiển thị lên trang chủ
        public async Task<IActionResult> Index()
        {
            var rooms = await _context.Rooms
                .Where(r => r.IsAvailable)
                .Include(r => r.Category)
                .Include(r => r.Owner)
                .OrderByDescending(r => r.Id)
                .Take(6)
                .ToListAsync();

            return View(rooms);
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
