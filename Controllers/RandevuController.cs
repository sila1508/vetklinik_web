using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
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

            if (!isAdmin)
            {
                if (isVet)
                    query = query.Where(r => r.Hekim != null && r.Hekim.UserId == userId);
                else
                    query = query.Where(r => r.SahipId == userId);
            }

            return View(await query.OrderByDescending(r => r.RandevuTarihi).ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Create(int? hayvanId = null)
        {
            var userId = GetUserId();
            var hayvanlar = await _db.Hayvanlar.Where(h => h.SahipId == userId).ToListAsync();

            if (!hayvanlar.Any())
            {
                TempData["Warning"] = "Randevu oluşturmak için önce evcil hayvanınızı eklemelisiniz.";
                return RedirectToAction("Create", "Hayvan");
            }

            var vm = new ViewModels.RandevuOlusturVM { HayvanId = hayvanId };
            await DoldurSelectListler(vm);
            return View(vm);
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
            var isAdmin = User.IsInRole("Admin");
            var hayvan = await _db.Hayvanlar.FindAsync(vm.HayvanId);
            if (hayvan == null || (!isAdmin && hayvan.SahipId != userId))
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

            var (basarili, mesaj) = await _randevuService.RandevuOlusturAsync(dto, userId, isAdmin);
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
            var isAdmin = User.IsInRole("Admin");
            var isVet = User.IsInRole("Veteriner");

            var randevu = await _db.Randevular
                .Include(r => r.Hayvan)
                .Include(r => r.Hekim)
                .Include(r => r.Hizmet)
                .Include(r => r.Sahip)
                .Include(r => r.MuayeneNotu)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            var yetkili = isAdmin
                || randevu.SahipId == userId
                || (isVet && randevu.Hekim?.UserId == userId);

            if (!yetkili) return Forbid();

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
            var userId = GetUserId();
            var randevu = await _db.Randevular
                .Include(r => r.Hekim)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();

            if (!User.IsInRole("Admin") && randevu.Hekim?.UserId != userId)
                return Forbid();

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
            var userId = GetUserId();
            var randevu = await _db.Randevular
                .Include(r => r.Hekim)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();

            if (!User.IsInRole("Admin") && randevu.Hekim?.UserId != userId)
                return Forbid();

            if (randevu.Durum == RandevuDurumu.Bekliyor)
            {
                randevu.Durum = RandevuDurumu.Reddedildi;
                randevu.RedNedeni = nedeni?.Trim();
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
            var userId = GetUserId();
            var randevu = await _db.Randevular
                .Include(r => r.Hayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Hekim)
                .Include(r => r.MuayeneNotu)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();

            if (!User.IsInRole("Admin") && randevu.Hekim?.UserId != userId)
                return Forbid();

            if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
            {
                TempData["Error"] = "Muayene notu yalnızca onaylanmış veya tamamlanmış randevular için girilebilir.";
                return RedirectToAction(nameof(Details), new { id = randevu.Id });
            }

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
            var userId = GetUserId();
            var randevu = await _db.Randevular
                .Include(r => r.Hayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Hekim)
                .FirstOrDefaultAsync(r => r.Id == vm.RandevuId);
            if (randevu == null) return NotFound();

            if (!User.IsInRole("Admin") && randevu.Hekim?.UserId != userId)
                return Forbid();

            if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
            {
                TempData["Error"] = "Muayene notu yalnızca onaylanmış veya tamamlanmış randevular için kaydedilebilir.";
                return RedirectToAction(nameof(Details), new { id = randevu.Id });
            }

            if (!ModelState.IsValid)
            {
                vm.HayvanIsim = randevu.Hayvan?.Isim;
                vm.HizmetAd = randevu.Hizmet?.Ad;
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

            randevu.Durum = RandevuDurumu.Tamamlandi;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Muayene notu kaydedildi.";
            return RedirectToAction(nameof(Details), new { id = vm.RandevuId });
        }

        // AJAX: Seçilen hizmeti verebilen aktif hekimleri getir
        [HttpGet]
        public async Task<IActionResult> HizmeteGoreHekimler(int hizmetId)
        {
            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null || !hizmet.Aktif)
                return Json(Array.Empty<object>());

            var hekimler = await _db.Hekimler
                .Include(h => h.HekimHizmetler)
                .Where(h => h.Aktif
                         && h.KlinikId == hizmet.KlinikId
                         && h.HekimHizmetler.Any(hh => hh.HizmetId == hizmetId))
                .OrderBy(h => h.AdSoyad)
                .Select(h => new { id = h.Id, adSoyad = h.AdSoyad, uzmanlik = h.UzmanlikAlanlari })
                .ToListAsync();

            return Json(hekimler);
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
