using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class KlinikController : Controller
    {
        private readonly ApplicationDbContext _db;
        public KlinikController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index() =>
            View(await _db.Klinikler.Include(k => k.Hekimler).Include(k => k.Hizmetler).ToListAsync());

        [HttpGet]
        public IActionResult Create() => View(new ViewModels.KlinikVM());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ViewModels.KlinikVM vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var model = new Klinik
            {
                Ad = vm.Ad,
                Adres = vm.Adres,
                Telefon = vm.Telefon,
                AcilisSaati = vm.AcilisSaati,
                KapanisSaati = vm.KapanisSaati,
                Aktif = vm.Aktif
            };

            _db.Klinikler.Add(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Klinik başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var klinik = await _db.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();

            var vm = new ViewModels.KlinikVM
            {
                Id = klinik.Id,
                Ad = klinik.Ad,
                Adres = klinik.Adres,
                Telefon = klinik.Telefon,
                AcilisSaati = klinik.AcilisSaati,
                KapanisSaati = klinik.KapanisSaati,
                Aktif = klinik.Aktif
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ViewModels.KlinikVM vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var klinik = await _db.Klinikler.FindAsync(vm.Id);
            if (klinik == null) return NotFound();

            klinik.Ad = vm.Ad;
            klinik.Adres = vm.Adres;
            klinik.Telefon = vm.Telefon;
            klinik.AcilisSaati = vm.AcilisSaati;
            klinik.KapanisSaati = vm.KapanisSaati;
            klinik.Aktif = vm.Aktif;

            _db.Klinikler.Update(klinik);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Klinik bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var klinik = await _db.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();
            return View(klinik);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var klinik = await _db.Klinikler.FindAsync(id);
            if (klinik != null) _db.Klinikler.Remove(klinik);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Klinik silindi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var klinik = await _db.Klinikler
                .Include(k => k.Hekimler)
                .Include(k => k.Hizmetler)
                .FirstOrDefaultAsync(k => k.Id == id);
            if (klinik == null) return NotFound();
            return View(klinik);
        }
    }
}
