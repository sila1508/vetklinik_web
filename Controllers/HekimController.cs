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
            View(await _db.Hekimler
                .Include(h => h.Klinik)
                .Include(h => h.HekimHizmetler)
                    .ThenInclude(hh => hh.Hizmet)
                .ToListAsync());

        private async Task DoldurFormListeleriAsync(int? seciliKlinikId = null)
        {
            ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad", seciliKlinikId);
            ViewBag.TumHizmetler = await _db.Hizmetler
                .Include(h => h.Klinik)
                .Where(h => h.Aktif)
                .OrderBy(h => h.KlinikId)
                .ThenBy(h => h.Ad)
                .ToListAsync();
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await DoldurFormListeleriAsync();
            return View(new ViewModels.HekimVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ViewModels.HekimVM vm)
        {
            if (!ModelState.IsValid)
            {
                await DoldurFormListeleriAsync(vm.KlinikId);
                return View(vm);
            }

            var model = new Hekim
            {
                KlinikId = vm.KlinikId!.Value,
                AdSoyad = vm.AdSoyad.Trim(),
                UzmanlikAlanlari = vm.UzmanlikAlanlari?.Trim(),
                Telefon = vm.Telefon?.Trim(),
                Email = vm.Email?.Trim(),
                Aktif = vm.Aktif
            };

            _db.Hekimler.Add(model);
            await _db.SaveChangesAsync();

            if (vm.SeciliHizmetIds.Any())
            {
                var gecerliHizmetIds = await _db.Hizmetler
                    .Where(h => h.KlinikId == model.KlinikId && vm.SeciliHizmetIds.Contains(h.Id))
                    .Select(h => h.Id)
                    .ToListAsync();

                foreach (var hizmetId in gecerliHizmetIds.Distinct())
                {
                    _db.HekimHizmetler.Add(new HekimHizmet
                    {
                        HekimId = model.Id,
                        HizmetId = hizmetId
                    });
                }
                await _db.SaveChangesAsync();
            }

            TempData["Success"] = $"{model.AdSoyad} hekim olarak eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hekim = await _db.Hekimler
                .Include(h => h.HekimHizmetler)
                .FirstOrDefaultAsync(h => h.Id == id);
            if (hekim == null) return NotFound();

            var vm = new ViewModels.HekimVM
            {
                Id = hekim.Id,
                KlinikId = hekim.KlinikId,
                AdSoyad = hekim.AdSoyad,
                UzmanlikAlanlari = hekim.UzmanlikAlanlari,
                Telefon = hekim.Telefon,
                Email = hekim.Email,
                Aktif = hekim.Aktif,
                SeciliHizmetIds = hekim.HekimHizmetler.Select(hh => hh.HizmetId).ToList()
            };
            await DoldurFormListeleriAsync(hekim.KlinikId);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ViewModels.HekimVM vm)
        {
            if (!ModelState.IsValid)
            {
                await DoldurFormListeleriAsync(vm.KlinikId);
                return View(vm);
            }

            var hekim = await _db.Hekimler
                .Include(h => h.HekimHizmetler)
                .FirstOrDefaultAsync(h => h.Id == vm.Id);
            if (hekim == null) return NotFound();

            hekim.KlinikId = vm.KlinikId!.Value;
            hekim.AdSoyad = vm.AdSoyad.Trim();
            hekim.UzmanlikAlanlari = vm.UzmanlikAlanlari?.Trim();
            hekim.Telefon = vm.Telefon?.Trim();
            hekim.Email = vm.Email?.Trim();
            hekim.Aktif = vm.Aktif;

            _db.HekimHizmetler.RemoveRange(hekim.HekimHizmetler);
            if (vm.SeciliHizmetIds.Any())
            {
                var gecerliHizmetIds = await _db.Hizmetler
                    .Where(h => h.KlinikId == hekim.KlinikId && vm.SeciliHizmetIds.Contains(h.Id))
                    .Select(h => h.Id)
                    .ToListAsync();

                foreach (var hizmetId in gecerliHizmetIds.Distinct())
                {
                    _db.HekimHizmetler.Add(new HekimHizmet
                    {
                        HekimId = hekim.Id,
                        HizmetId = hizmetId
                    });
                }
            }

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
            if (model.BitisSaati <= model.BaslangicSaati)
            {
                TempData["Error"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
                return RedirectToAction(nameof(Musaitlikler), new { id = model.HekimId });
            }

            var cakisanVarMi = await _db.HekimMusaitlikler.AnyAsync(m =>
                m.HekimId == model.HekimId &&
                m.Gun == model.Gun &&
                model.BaslangicSaati < m.BitisSaati &&
                model.BitisSaati > m.BaslangicSaati);

            if (cakisanVarMi)
            {
                TempData["Error"] = "Bu gün için mevcut çalışma saatleriyle çakışan bir aralık tanımlanamaz.";
                return RedirectToAction(nameof(Musaitlikler), new { id = model.HekimId });
            }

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
