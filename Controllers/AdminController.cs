using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var vm = new AdminDashboardVm
            {
                ToplamKlinik = await _db.Klinikler.CountAsync(),
                ToplamHekim = await _db.Hekimler.CountAsync(),
                ToplamUye = _userManager.Users.Count(),
                ToplamHayvan = await _db.Hayvanlar.CountAsync(),
                ToplamRandevu = await _db.Randevular.CountAsync(),
                BekleyenRandevu = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
                SonRandevular = await _db.Randevular
                    .Include(r => r.Hayvan)
                    .Include(r => r.Hekim)
                    .Include(r => r.Hizmet)
                    .OrderByDescending(r => r.OlusturmaTarihi)
                    .Take(10)
                    .ToListAsync()
            };
            return View(vm);
        }

        // --- Kullanıcı Yönetimi ---
        public async Task<IActionResult> Kullanicilar()
        {
            var users = await _userManager.Users.ToListAsync();
            var userRoles = new List<(ApplicationUser user, IList<string> roles)>();
            foreach (var u in users)
                userRoles.Add((u, await _userManager.GetRolesAsync(u)));
            return View(userRoles);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RolDegistir(string userId, string rol)
        {
            string[] gecerliRoller = { "Admin", "Veteriner", "Uye" };
            if (!gecerliRoller.Contains(rol))
            {
                TempData["Error"] = "Geçersiz rol seçimi.";
                return RedirectToAction(nameof(Kullanicilar));
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var mevcutRoller = await _userManager.GetRolesAsync(user);
            if (mevcutRoller.Any())
                await _userManager.RemoveFromRolesAsync(user, mevcutRoller);

            await _userManager.AddToRoleAsync(user, rol);
            await _userManager.UpdateSecurityStampAsync(user);

            if (rol == "Veteriner" && !string.IsNullOrEmpty(user.Email))
            {
                var hekim = await _db.Hekimler.FirstOrDefaultAsync(h => h.Email == user.Email && h.UserId == null);
                if (hekim != null)
                {
                    hekim.UserId = user.Id;
                    await _db.SaveChangesAsync();
                }
            }
            else if (rol != "Veteriner")
            {
                var bagliHekimler = await _db.Hekimler.Where(h => h.UserId == user.Id).ToListAsync();
                if (bagliHekimler.Any())
                {
                    foreach (var h in bagliHekimler)
                        h.UserId = null;
                    await _db.SaveChangesAsync();
                }
            }

            TempData["Success"] = $"{user.AdSoyad} kullanıcısının rolü '{rol}' olarak güncellendi.";
            return RedirectToAction(nameof(Kullanicilar));
        }

        // --- Randevu Onay/Red ---
        public async Task<IActionResult> Randevular(string? durum = null)
        {
            var query = _db.Randevular
                .Include(r => r.Hayvan)
                .Include(r => r.Hekim)
                .Include(r => r.Hizmet)
                .Include(r => r.Sahip)
                .AsQueryable();

            if (durum == "Bekliyor")
                query = query.Where(r => r.Durum == RandevuDurumu.Bekliyor);

            ViewBag.Durum = durum;
            return View(await query.OrderByDescending(r => r.RandevuTarihi).ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuOnayla(int id)
        {
            var randevu = await _db.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();
            randevu.Durum = RandevuDurumu.Onaylandi;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Randevu onaylandı.";
            return RedirectToAction(nameof(Randevular));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuReddet(int id, string? nedeni)
        {
            var randevu = await _db.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();
            randevu.Durum = RandevuDurumu.Reddedildi;
            randevu.RedNedeni = nedeni;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Randevu reddedildi.";
            return RedirectToAction(nameof(Randevular));
        }

        // --- Rapor ---
        public async Task<IActionResult> Rapor()
        {
            var gruplar = await _db.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum == RandevuDurumu.Tamamlandi || r.Durum == RandevuDurumu.Onaylandi)
                .GroupBy(r => new { r.HizmetId, r.Hizmet!.Ad, r.Hizmet.Ucret })
                .Select(g => new
                {
                    g.Key.HizmetId,
                    HizmetAd = g.Key.Ad,
                    g.Key.Ucret,
                    RandevuSayisi = g.Count()
                })
                .ToListAsync();

            var rapor = gruplar
                .Select(g => new VetClinic.DTOs.HizmetRaporDto
                {
                    HizmetId = g.HizmetId,
                    HizmetAd = g.HizmetAd,
                    RandevuSayisi = g.RandevuSayisi,
                    ToplamCiro = g.Ucret * g.RandevuSayisi
                })
                .OrderByDescending(r => r.ToplamCiro)
                .ToList();

            return View(rapor);
        }
    }

    public class AdminDashboardVm
    {
        public int ToplamKlinik { get; set; }
        public int ToplamHekim { get; set; }
        public int ToplamUye { get; set; }
        public int ToplamHayvan { get; set; }
        public int ToplamRandevu { get; set; }
        public int BekleyenRandevu { get; set; }
        public List<Randevu> SonRandevular { get; set; } = new();
    }
}
