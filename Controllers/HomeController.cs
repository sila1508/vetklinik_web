using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _db;

        public HomeController(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var klinikler = await _db.Klinikler
                .Include(k => k.Hekimler)
                .Include(k => k.Hizmetler)
                .Where(k => k.Aktif)
                .ToListAsync();
            return View(klinikler);
        }

        public async Task<IActionResult> Hizmetler()
        {
            var hizmetler = await _db.Hizmetler
                .Include(h => h.Klinik)
                .Where(h => h.Aktif)
                .ToListAsync();
            return View(hizmetler);
        }

        public async Task<IActionResult> Hekimler()
        {
            var hekimler = await _db.Hekimler
                .Include(h => h.Klinik)
                .Include(h => h.Musaitlikler)
                .Include(h => h.HekimHizmetler)
                    .ThenInclude(hh => hh.Hizmet)
                .Where(h => h.Aktif)
                .ToListAsync();
            return View(hekimler);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }

    public class ErrorViewModel
    {
        public string? RequestId { get; set; }
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
