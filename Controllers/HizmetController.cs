using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class HizmetController : Controller
    {
        private readonly ApplicationDbContext _db;
        public HizmetController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index() =>
            View(await _db.Hizmetler.Include(h => h.Klinik).ToListAsync());

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad");
            return View(new ViewModels.HizmetVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ViewModels.HizmetVM vm)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad", vm.KlinikId);
                return View(vm);
            }

            var model = new Hizmet
            {
                KlinikId = vm.KlinikId!.Value,
                Ad = vm.Ad,
                SureDakika = vm.SureDakika!.Value,
                Ucret = vm.Ucret!.Value,
                Aciklama = vm.Aciklama,
                Aktif = vm.Aktif
            };

            _db.Hizmetler.Add(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{model.Ad} hizmeti başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();

            var vm = new ViewModels.HizmetVM
            {
                Id = hizmet.Id,
                KlinikId = hizmet.KlinikId,
                Ad = hizmet.Ad,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Aciklama = hizmet.Aciklama,
                Aktif = hizmet.Aktif
            };
            ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad", hizmet.KlinikId);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ViewModels.HizmetVM vm)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad", vm.KlinikId);
                return View(vm);
            }

            var hizmet = await _db.Hizmetler.FindAsync(vm.Id);
            if (hizmet == null) return NotFound();

            hizmet.KlinikId = vm.KlinikId!.Value;
            hizmet.Ad = vm.Ad;
            hizmet.SureDakika = vm.SureDakika!.Value;
            hizmet.Ucret = vm.Ucret!.Value;
            hizmet.Aciklama = vm.Aciklama;
            hizmet.Aktif = vm.Aktif;

            _db.Hizmetler.Update(hizmet);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Hizmet bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var hizmet = await _db.Hizmetler.Include(h => h.Klinik).FirstOrDefaultAsync(h => h.Id == id);
            if (hizmet == null) return NotFound();
            return View(hizmet);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet != null) _db.Hizmetler.Remove(hizmet);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Hizmet silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
