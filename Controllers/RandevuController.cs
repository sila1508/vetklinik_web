using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VetClinic.Data;
using VetClinic.DTOs;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IRandevuService _randevuService;

        public RandevuController(ApplicationDbContext db, IRandevuService randevuService)
        {
            _db = db;
            _randevuService = randevuService;
        }

        private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        public async Task<IActionResult> Index()
        {
            var userId = GetUserId();
            var isAdmin = User.IsInRole("Admin");
            var isVet = User.IsInRole("Veteriner");

            var query = _db.Randevular
                .Include(r => r.Hayvan)
                .Include(r => r.Hekim)
                .Include(r => r.Hizmet)
                .Include(r => r.Sahip)
                .AsQueryable();

            if (!isAdmin && !isVet)
                query = query.Where(r => r.SahipId == userId);

            return View(await query.OrderByDescending(r => r.RandevuTarihi).ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var userId = GetUserId();
            var hayvanlar = await _db.Hayvanlar.Where(h => h.SahipId == userId).ToListAsync();

            if (!hayvanlar.Any())
            {
                TempData["Warning"] = "Randevu oluşturmak için önce evcil hayvanınızı eklemelisiniz.";
                return RedirectToAction("Create", "Hayvan");
            }

            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Isim");
            ViewBag.Hizmetler = new SelectList(await _db.Hizmetler.Where(h => h.Aktif).ToListAsync(), "Id", "Ad");
            ViewBag.Hekimler = new SelectList(await _db.Hekimler.Where(h => h.Aktif).ToListAsync(), "Id", "AdSoyad");
            return View(new ViewModels.RandevuOlusturVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ViewModels.RandevuOlusturVM vm)
        {
            if (!ModelState.IsValid)
            {
                await DoldurSelectListler(vm);
                return View(vm);
            }

            var userId = GetUserId();
            var hayvan = await _db.Hayvanlar.FindAsync(vm.HayvanId);
            if (hayvan == null || hayvan.SahipId != userId)
            {
                ModelState.AddModelError(nameof(vm.HayvanId), "Geçersiz evcil hayvan seçimi.");
                await DoldurSelectListler(vm);
                return View(vm);
            }

            var dto = new RandevuOlusturDto
            {
                HayvanId = vm.HayvanId!.Value,
                HekimId = vm.HekimId!.Value,
                HizmetId = vm.HizmetId!.Value,
                RandevuTarihi = vm.RandevuTarihi!.Value,
                SahipNotu = vm.SahipNotu
            };

            var (basarili, mesaj) = await _randevuService.RandevuOlusturAsync(dto, userId);
            if (basarili)
            {
                TempData["Success"] = mesaj;
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", mesaj);
            await DoldurSelectListler(vm);
            return View(vm);
        }

        private async Task DoldurSelectListler(ViewModels.RandevuOlusturVM vm)
        {
            var userId = GetUserId();
            ViewBag.Hayvanlar = new SelectList(await _db.Hayvanlar.Where(h => h.SahipId == userId).ToListAsync(), "Id", "Isim", vm.HayvanId);
            ViewBag.Hizmetler = new SelectList(await _db.Hizmetler.Where(h => h.Aktif).ToListAsync(), "Id", "Ad", vm.HizmetId);
            ViewBag.Hekimler = new SelectList(await _db.Hekimler.Where(h => h.Aktif).ToListAsync(), "Id", "AdSoyad", vm.HekimId);
        }

        public async Task<IActionResult> Details(int id)
        {
            var userId = GetUserId();
            var randevu = await _db.Randevular
                .Include(r => r.Hayvan)
                .Include(r => r.Hekim)
                .Include(r => r.Hizmet)
                .Include(r => r.Sahip)
                .Include(r => r.MuayeneNotu)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();
            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner") && randevu.SahipId != userId)
                return Forbid();

            return View(randevu);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Iptal(int id)
        {
            var userId = GetUserId();
            var randevu = await _db.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();
            if (!User.IsInRole("Admin") && randevu.SahipId != userId) return Forbid();

            if (randevu.Durum == RandevuDurumu.Bekliyor || randevu.Durum == RandevuDurumu.Onaylandi)
            {
                randevu.Durum = RandevuDurumu.IptalEdildi;
                await _db.SaveChangesAsync();
                TempData["Success"] = "Randevu iptal edildi.";
            }
            else
            {
                TempData["Error"] = "Bu randevu iptal edilemez.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Onayla(int id)
        {
            var randevu = await _db.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();

            if (randevu.Durum == RandevuDurumu.Bekliyor)
            {
                randevu.Durum = RandevuDurumu.Onaylandi;
                await _db.SaveChangesAsync();
                TempData["Success"] = "Randevu onaylandı.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Reddet(int id, string? nedeni)
        {
            var randevu = await _db.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();

            if (randevu.Durum == RandevuDurumu.Bekliyor)
            {
                randevu.Durum = RandevuDurumu.Reddedildi;
                randevu.RedNedeni = nedeni;
                await _db.SaveChangesAsync();
                TempData["Success"] = "Randevu reddedildi.";
            }
            return RedirectToAction(nameof(Index));
        }

        // Veteriner: Muayene notu girme
        [HttpGet]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> MuayeneNotu(int id)
        {
            var randevu = await _db.Randevular
                .Include(r => r.Hayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.MuayeneNotu)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();

            var vm = new ViewModels.MuayeneNotuVM
            {
                RandevuId = randevu.Id,
                HayvanIsim = randevu.Hayvan?.Isim,
                HizmetAd = randevu.Hizmet?.Ad,
                Teshis = randevu.MuayeneNotu?.Teshis,
                Tedavi = randevu.MuayeneNotu?.Tedavi,
                Ilaclar = randevu.MuayeneNotu?.Ilaclar,
                Not = randevu.MuayeneNotu?.Not,
                KontrolTarihi = randevu.MuayeneNotu?.KontrolTarihi
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> MuayeneNotuKaydet(ViewModels.MuayeneNotuVM vm)
        {
            if (!ModelState.IsValid)
            {
                var randevuBilgi = await _db.Randevular
                    .Include(r => r.Hayvan)
                    .Include(r => r.Hizmet)
                    .FirstOrDefaultAsync(r => r.Id == vm.RandevuId);
                vm.HayvanIsim = randevuBilgi?.Hayvan?.Isim;
                vm.HizmetAd = randevuBilgi?.Hizmet?.Ad;
                return View("MuayeneNotu", vm);
            }

            var mevcutNot = await _db.MuayeneNotlari.FirstOrDefaultAsync(m => m.RandevuId == vm.RandevuId);
            if (mevcutNot == null)
            {
                var yeniNot = new MuayeneNotu
                {
                    RandevuId = vm.RandevuId,
                    Not = vm.Not?.Trim() ?? string.Empty,
                    Teshis = vm.Teshis?.Trim(),
                    Tedavi = vm.Tedavi?.Trim(),
                    Ilaclar = vm.Ilaclar?.Trim(),
                    KontrolTarihi = vm.KontrolTarihi
                };
                _db.MuayeneNotlari.Add(yeniNot);
            }
            else
            {
                mevcutNot.Not = vm.Not?.Trim() ?? string.Empty;
                mevcutNot.Teshis = vm.Teshis?.Trim();
                mevcutNot.Tedavi = vm.Tedavi?.Trim();
                mevcutNot.Ilaclar = vm.Ilaclar?.Trim();
                mevcutNot.KontrolTarihi = vm.KontrolTarihi;
            }

            // Randevu tamamlandı olarak işaretle
            var randevu = await _db.Randevular.FindAsync(vm.RandevuId);
            if (randevu != null) randevu.Durum = RandevuDurumu.Tamamlandi;

            await _db.SaveChangesAsync();
            TempData["Success"] = "Muayene notu kaydedildi.";
            return RedirectToAction(nameof(Details), new { id = vm.RandevuId });
        }

        // AJAX: Müsait saatleri getir
        [HttpGet]
        public async Task<IActionResult> MusaitSaatler(int hekimId, int hizmetId, string tarih)
        {
            if (!DateTime.TryParse(tarih, out var tarihDt))
                return BadRequest("Geçersiz tarih.");

            var saatler = await _randevuService.MusaitSaatleriGetirAsync(hekimId, hizmetId, tarihDt);
            return Json(saatler);
        }
    }
}
