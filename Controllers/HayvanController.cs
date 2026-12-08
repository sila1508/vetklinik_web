using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Controllers
{
    [Authorize]
    public class HayvanController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;
        private static readonly string[] IzinliFotoUzantilari = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

        public HayvanController(ApplicationDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        private async Task<bool> VeterinerRandevusuVarMiAsync(int hayvanId, string userId)
        {
            if (!User.IsInRole("Veteriner")) return false;
            return await _db.Randevular
                .Include(r => r.Hekim)
                .AnyAsync(r => r.HayvanId == hayvanId && r.Hekim != null && r.Hekim.UserId == userId);
        }

        private async Task<bool> HayvanSaglikErisimiVarMiAsync(Hayvan hayvan)
        {
            var userId = GetUserId();
            if (User.IsInRole("Admin") || hayvan.SahipId == userId)
                return true;
            return await VeterinerRandevusuVarMiAsync(hayvan.Id, userId);
        }

        public async Task<IActionResult> Index()
        {
            var userId = GetUserId();
            var isAdmin = User.IsInRole("Admin");
            var isVet = User.IsInRole("Veteriner");

            var query = _db.Hayvanlar.Include(h => h.Sahip).AsQueryable();
            if (!isAdmin)
            {
                if (isVet)
                {
                    var vetHayvanIds = await _db.Randevular
                        .Include(r => r.Hekim)
                        .Where(r => r.Hekim != null && r.Hekim.UserId == userId)
                        .Select(r => r.HayvanId)
                        .Distinct()
                        .ToListAsync();
                    query = query.Where(h => h.SahipId == userId || vetHayvanIds.Contains(h.Id));
                }
                else
                {
                    query = query.Where(h => h.SahipId == userId);
                }
            }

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
                Isim = vm.Isim.Trim(),
                Tur = vm.Tur,
                Irk = vm.Irk?.Trim(),
                DogumTarihi = vm.DogumTarihi,
                Kilo = vm.Kilo,
                Cinsiyet = vm.Cinsiyet,
                Notlar = vm.Notlar?.Trim()
            };

            if (foto != null && foto.Length > 0)
            {
                var uzanti = Path.GetExtension(foto.FileName).ToLowerInvariant();
                if (!IzinliFotoUzantilari.Contains(uzanti))
                {
                    ModelState.AddModelError(nameof(vm.FotografYolu), "Sadece resim dosyası yüklenebilir (.jpg, .png, .gif, .webp).");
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
                var uzanti = Path.GetExtension(foto.FileName).ToLowerInvariant();
                if (!IzinliFotoUzantilari.Contains(uzanti))
                {
                    ModelState.AddModelError(nameof(vm.FotografYolu), "Sadece resim dosyası yüklenebilir (.jpg, .png, .gif, .webp).");
                    return View(vm);
                }
                var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
                var kayitYolu = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
                Directory.CreateDirectory(kayitYolu);
                using var stream = new FileStream(Path.Combine(kayitYolu, dosyaAdi), FileMode.Create);
                await foto.CopyToAsync(stream);
                mevcutHayvan.FotografYolu = $"/uploads/hayvanlar/{dosyaAdi}";
            }

            mevcutHayvan.Isim = vm.Isim.Trim();
            mevcutHayvan.Tur = vm.Tur;
            mevcutHayvan.Irk = vm.Irk?.Trim();
            mevcutHayvan.DogumTarihi = vm.DogumTarihi;
            mevcutHayvan.Kilo = vm.Kilo;
            mevcutHayvan.Cinsiyet = vm.Cinsiyet;
            mevcutHayvan.Notlar = vm.Notlar?.Trim();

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
            if (!await HayvanSaglikErisimiVarMiAsync(hayvan)) return Forbid();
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

        // --- Aşı Kayıtları (Create, Update, Delete) ---
        [HttpGet]
        public async Task<IActionResult> AsiEkle(int hayvanId)
        {
            var hayvan = await _db.Hayvanlar.FindAsync(hayvanId);
            if (hayvan == null) return NotFound();
            if (!await HayvanSaglikErisimiVarMiAsync(hayvan)) return Forbid();

            ViewBag.Hayvan = hayvan;
            return View(new ViewModels.AsiKaydiVM { HayvanId = hayvanId, YapilanTarih = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiEkle(ViewModels.AsiKaydiVM vm)
        {
            var hayvan = await _db.Hayvanlar.FindAsync(vm.HayvanId);
            if (hayvan == null) return NotFound();
            if (!await HayvanSaglikErisimiVarMiAsync(hayvan)) return Forbid();

            if (!ModelState.IsValid)
            {
                ViewBag.Hayvan = hayvan;
                return View(vm);
            }

            var model = new AsiKaydi
            {
                HayvanId = vm.HayvanId,
                AsiAdi = vm.AsiAdi.Trim(),
                YapilanTarih = vm.YapilanTarih!.Value,
                SonrakiDozTarihi = vm.SonrakiDozTarihi,
                UygulayanHekim = vm.UygulayanHekim?.Trim(),
                Notlar = vm.Notlar?.Trim()
            };

            _db.AsiKayitlari.Add(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{vm.AsiAdi} aşısı kaydedildi.";
            return RedirectToAction(nameof(Details), new { id = vm.HayvanId });
        }

        [HttpGet]
        public async Task<IActionResult> AsiDuzenle(int id)
        {
            var asi = await _db.AsiKayitlari
                .Include(a => a.Hayvan)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (asi == null || asi.Hayvan == null) return NotFound();
            if (!await HayvanSaglikErisimiVarMiAsync(asi.Hayvan)) return Forbid();

            ViewBag.Hayvan = asi.Hayvan;
            var vm = new ViewModels.AsiKaydiVM
            {
                Id = asi.Id,
                HayvanId = asi.HayvanId,
                AsiAdi = asi.AsiAdi,
                YapilanTarih = asi.YapilanTarih,
                SonrakiDozTarihi = asi.SonrakiDozTarihi,
                UygulayanHekim = asi.UygulayanHekim,
                Notlar = asi.Notlar
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiDuzenle(ViewModels.AsiKaydiVM vm)
        {
            var asi = await _db.AsiKayitlari
                .Include(a => a.Hayvan)
                .FirstOrDefaultAsync(a => a.Id == vm.Id);
            if (asi == null || asi.Hayvan == null) return NotFound();
            if (!await HayvanSaglikErisimiVarMiAsync(asi.Hayvan)) return Forbid();

            if (!ModelState.IsValid)
            {
                ViewBag.Hayvan = asi.Hayvan;
                return View(vm);
            }

            asi.AsiAdi = vm.AsiAdi.Trim();
            asi.YapilanTarih = vm.YapilanTarih!.Value;
            asi.SonrakiDozTarihi = vm.SonrakiDozTarihi;
            asi.UygulayanHekim = vm.UygulayanHekim?.Trim();
            asi.Notlar = vm.Notlar?.Trim();

            await _db.SaveChangesAsync();
            TempData["Success"] = $"{asi.AsiAdi} aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Details), new { id = asi.HayvanId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiSil(int id, int hayvanId)
        {
            var asi = await _db.AsiKayitlari
                .Include(a => a.Hayvan)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (asi == null || asi.Hayvan == null) return NotFound();
            if (!await HayvanSaglikErisimiVarMiAsync(asi.Hayvan)) return Forbid();

            var hedefHayvanId = asi.HayvanId;
            _db.AsiKayitlari.Remove(asi);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Details), new { id = hedefHayvanId });
        }
    }
}
