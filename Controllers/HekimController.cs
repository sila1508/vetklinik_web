using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class HekimController : Controller
    {
        private readonly ApplicationDbContext _db;
        public HekimController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index() =>
            View(await _db.Hekimler.Include(h => h.Klinik).ToListAsync());

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad");
            return View(new ViewModels.HekimVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ViewModels.HekimVM vm)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad", vm.KlinikId);
                return View(vm);
            }

            var model = new Hekim
            {
                KlinikId = vm.KlinikId!.Value,
                AdSoyad = vm.AdSoyad,
                UzmanlikAlanlari = vm.UzmanlikAlanlari,
                Telefon = vm.Telefon,
                Email = vm.Email,
                Aktif = vm.Aktif
            };

            _db.Hekimler.Add(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{model.AdSoyad} hekim olarak eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hekim = await _db.Hekimler.FindAsync(id);
            if (hekim == null) return NotFound();

            var vm = new ViewModels.HekimVM
            {
                Id = hekim.Id,
                KlinikId = hekim.KlinikId,
                AdSoyad = hekim.AdSoyad,
                UzmanlikAlanlari = hekim.UzmanlikAlanlari,
                Telefon = hekim.Telefon,
                Email = hekim.Email,
                Aktif = hekim.Aktif
            };
            ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad", hekim.KlinikId);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ViewModels.HekimVM vm)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad", vm.KlinikId);
                return View(vm);
            }

            var hekim = await _db.Hekimler.FindAsync(vm.Id);
            if (hekim == null) return NotFound();

            hekim.KlinikId = vm.KlinikId!.Value;
            hekim.AdSoyad = vm.AdSoyad;
            hekim.UzmanlikAlanlari = vm.UzmanlikAlanlari;
            hekim.Telefon = vm.Telefon;
            hekim.Email = vm.Email;
            hekim.Aktif = vm.Aktif;

            _db.Hekimler.Update(hekim);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Hekim bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var hekim = await _db.Hekimler.Include(h => h.Klinik).FirstOrDefaultAsync(h => h.Id == id);
            if (hekim == null) return NotFound();
            return View(hekim);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hekim = await _db.Hekimler.FindAsync(id);
            if (hekim != null) _db.Hekimler.Remove(hekim);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Hekim silindi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Musaitlikler(int id)
        {
            var hekim = await _db.Hekimler
                .Include(h => h.Musaitlikler)
                .FirstOrDefaultAsync(h => h.Id == id);
            if (hekim == null) return NotFound();
            return View(hekim);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikEkle(HekimMusaitlik model)
        {
            ModelState.Remove("Hekim");
            if (ModelState.IsValid)
            {
                _db.HekimMusaitlikler.Add(model);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Müsaitlik eklendi.";
            }
            return RedirectToAction(nameof(Musaitlikler), new { id = model.HekimId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(int id, int hekimId)
        {
            var m = await _db.HekimMusaitlikler.FindAsync(id);
            if (m != null) _db.HekimMusaitlikler.Remove(m);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Müsaitlik silindi.";
            return RedirectToAction(nameof(Musaitlikler), new { id = hekimId });
        }
    }
}
