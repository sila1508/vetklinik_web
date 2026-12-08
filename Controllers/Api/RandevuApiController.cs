using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.DTOs;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = "ApiOrCookie")]
    public class RandevuApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IRandevuService _randevuService;

        public RandevuApiController(ApplicationDbContext db, IRandevuService randevuService)
        {
            _db = db;
            _randevuService = randevuService;
        }

        // GET /api/randevuapi — Admin tümünü, Veteriner kendi randevularını, Üye kendi randevularını görür
        [HttpGet]
        public async Task<ActionResult<IEnumerable<RandevuDto>>> GetAll()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole("Admin");
            var isVet = User.IsInRole("Veteriner");

            var query = _db.Randevular
                .Include(r => r.Hayvan)
                .Include(r => r.Hekim)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (!isAdmin)
            {
                if (isVet)
                    query = query.Where(r => r.Hekim != null && r.Hekim.UserId == userId);
                else
                    query = query.Where(r => r.SahipId == userId);
            }

            var randevular = await query
                .OrderByDescending(r => r.RandevuTarihi)
                .Select(r => new RandevuDto
                {
                    Id = r.Id,
                    HayvanIsim = r.Hayvan != null ? r.Hayvan.Isim : "",
                    HekimAd = r.Hekim != null ? r.Hekim.AdSoyad : "",
                    HizmetAd = r.Hizmet != null ? r.Hizmet.Ad : "",
                    RandevuTarihi = r.RandevuTarihi,
                    Durum = r.Durum.ToString(),
                    Ucret = r.Hizmet != null ? r.Hizmet.Ucret : 0,
                    SahipNotu = r.SahipNotu
                })
                .ToListAsync();

            return Ok(randevular);
        }

        // GET /api/randevuapi/{id}
        [HttpGet("{id:int}")]
        public async Task<ActionResult<RandevuDto>> GetById(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole("Admin");
            var isVet = User.IsInRole("Veteriner");

            var randevu = await _db.Randevular
                .Include(r => r.Hayvan)
                .Include(r => r.Hekim)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound(new { message = "Randevu bulunamadı." });

            var yetkili = isAdmin
                || randevu.SahipId == userId
                || (isVet && randevu.Hekim?.UserId == userId);
            if (!yetkili)
                return Forbid();

            return Ok(new RandevuDto
            {
                Id = randevu.Id,
                HayvanIsim = randevu.Hayvan?.Isim ?? "",
                HekimAd = randevu.Hekim?.AdSoyad ?? "",
                HizmetAd = randevu.Hizmet?.Ad ?? "",
                RandevuTarihi = randevu.RandevuTarihi,
                Durum = randevu.Durum.ToString(),
                Ucret = randevu.Hizmet?.Ucret ?? 0,
                SahipNotu = randevu.SahipNotu
            });
        }

        // POST /api/randevuapi — Yeni randevu
        [HttpPost]
        public async Task<ActionResult> Create([FromBody] RandevuOlusturDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var isAdmin = User.IsInRole("Admin");
            var hayvan = await _db.Hayvanlar.FindAsync(dto.HayvanId);
            if (hayvan == null) return NotFound(new { message = "Hayvan bulunamadı." });
            if (!isAdmin && hayvan.SahipId != userId)
                return Forbid();

            var (basarili, mesaj) = await _randevuService.RandevuOlusturAsync(dto, userId, isAdmin);
            if (!basarili)
                return BadRequest(new { message = mesaj });

            return Created("", new { message = mesaj });
        }

        // GET /api/randevuapi/rapor — Hizmet türüne göre rapor
        [HttpGet("rapor")]
        [Authorize(Policy = "ApiOrCookie", Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<HizmetRaporDto>>> GetRapor()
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
                .Select(g => new HizmetRaporDto
                {
                    HizmetId = g.HizmetId,
                    HizmetAd = g.HizmetAd,
                    RandevuSayisi = g.RandevuSayisi,
                    ToplamCiro = g.Ucret * g.RandevuSayisi
                })
                .OrderByDescending(r => r.ToplamCiro)
                .ToList();

            return Ok(rapor);
        }
    }
}
