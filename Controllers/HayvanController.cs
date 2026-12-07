using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Controllers
{
    [Authorize]
    public class HayvanController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;

        public HayvanController(ApplicationDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        public async Task<IActionResult> Index()
        {
            var userId = GetUserId();
            var isAdmin = User.IsInRole("Admin");

            var query = _db.Hayvanlar.Include(h => h.Sahip).AsQueryable();
            if (!isAdmin)
                query = query.Where(h => h.SahipId == userId);

            return View(await query.OrderBy(h => h.Isim).ToListAsync());
        }

        [HttpGet]
        public IActionResult Create() => View(new ViewModels.HayvanVM());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ViewModels.HayvanVM vm, IFormFile? foto)
        {
            if (!ModelState.IsValid) return View(vm);

            var model = new Hayvan
            {
                SahipId = GetUserId(),
                Isim = vm.Isim,
                Tur = vm.Tur,
                Irk = vm.Irk,
                DogumTarihi = vm.DogumTarihi,
                Kilo = vm.Kilo,
                Cinsiyet = vm.Cinsiyet,
                Notlar = vm.Notlar
            };

            if (foto != null && foto.Length > 0)
            {
                var uzanti = Path.GetExtension(foto.FileName).ToLower();
                var izinliUzantilar = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                if (!izinliUzantilar.Contains(uzanti))
                {
                    ModelState.AddModelError(nameof(vm.FotografYolu), "Sadece resim dosyası yüklenebilir (.jpg, .png, .webp).");
                    return View(vm);
                }
                var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
                var kayitYolu = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
                Directory.CreateDirectory(kayitYolu);
                using var stream = new FileStream(Path.Combine(kayitYolu, dosyaAdi), FileMode.Create);
                await foto.CopyToAsync(stream);
                model.FotografYolu = $"/uploads/hayvanlar/{dosyaAdi}";
            }

            _db.Hayvanlar.Add(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{model.Isim} başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await _db.Hayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();
            if (!User.IsInRole("Admin") && hayvan.SahipId != GetUserId())
                return Forbid();

            var vm = new ViewModels.HayvanVM
            {
                Id = hayvan.Id,
                Isim = hayvan.Isim,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                DogumTarihi = hayvan.DogumTarihi,
                Kilo = hayvan.Kilo,
                Cinsiyet = hayvan.Cinsiyet,
                Notlar = hayvan.Notlar,
                FotografYolu = hayvan.FotografYolu
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ViewModels.HayvanVM vm, IFormFile? foto)
        {
            var mevcutHayvan = await _db.Hayvanlar.FindAsync(vm.Id);
            if (mevcutHayvan == null) return NotFound();
            if (!User.IsInRole("Admin") && mevcutHayvan.SahipId != GetUserId()) return Forbid();

            if (!ModelState.IsValid) return View(vm);

            if (foto != null && foto.Length > 0)
            {
                var uzanti = Path.GetExtension(foto.FileName).ToLower();
                var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
                var kayitYolu = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
                Directory.CreateDirectory(kayitYolu);
                using var stream = new FileStream(Path.Combine(kayitYolu, dosyaAdi), FileMode.Create);
                await foto.CopyToAsync(stream);
                mevcutHayvan.FotografYolu = $"/uploads/hayvanlar/{dosyaAdi}";
            }

            mevcutHayvan.Isim = vm.Isim;
            mevcutHayvan.Tur = vm.Tur;
            mevcutHayvan.Irk = vm.Irk;
            mevcutHayvan.DogumTarihi = vm.DogumTarihi;
            mevcutHayvan.Kilo = vm.Kilo;
            mevcutHayvan.Cinsiyet = vm.Cinsiyet;
            mevcutHayvan.Notlar = vm.Notlar;

            await _db.SaveChangesAsync();
            TempData["Success"] = "Hayvan bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var hayvan = await _db.Hayvanlar
                .Include(h => h.AsiKayitlari)
                .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
                .Include(h => h.Randevular).ThenInclude(r => r.Hekim)
                .FirstOrDefaultAsync(h => h.Id == id);
            if (hayvan == null) return NotFound();
            if (!User.IsInRole("Admin") && hayvan.SahipId != GetUserId()) return Forbid();
            return View(hayvan);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await _db.Hayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();
            if (!User.IsInRole("Admin") && hayvan.SahipId != GetUserId()) return Forbid();
            return View(hayvan);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hayvan = await _db.Hayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();
            if (!User.IsInRole("Admin") && hayvan.SahipId != GetUserId()) return Forbid();
            _db.Hayvanlar.Remove(hayvan);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Hayvan silindi.";
            return RedirectToAction(nameof(Index));
        }

        // --- Aşı Kayıtları ---
        [HttpGet]
        public async Task<IActionResult> AsiEkle(int hayvanId)
        {
            var hayvan = await _db.Hayvanlar.FindAsync(hayvanId);
            if (hayvan == null) return NotFound();
            if (!User.IsInRole("Admin") && hayvan.SahipId != GetUserId()) return Forbid();
            ViewBag.Hayvan = hayvan;
            return View(new ViewModels.AsiKaydiVM { HayvanId = hayvanId, YapilanTarih = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiEkle(ViewModels.AsiKaydiVM vm)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Hayvan = await _db.Hayvanlar.FindAsync(vm.HayvanId);
                return View(vm);
            }

            var model = new AsiKaydi
            {
                HayvanId = vm.HayvanId,
                AsiAdi = vm.AsiAdi,
                YapilanTarih = vm.YapilanTarih!.Value,
                SonrakiDozTarihi = vm.SonrakiDozTarihi,
                Notlar = vm.Notlar
            };

            _db.AsiKayitlari.Add(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{vm.AsiAdi} aşısı kaydedildi.";
            return RedirectToAction(nameof(Details), new { id = vm.HayvanId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiSil(int id, int hayvanId)
        {
            var asi = await _db.AsiKayitlari.FindAsync(id);
            if (asi != null) _db.AsiKayitlari.Remove(asi);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Details), new { id = hayvanId });
        }
    }
}
