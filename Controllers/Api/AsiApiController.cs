using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.DTOs;
using VetClinic.Models;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class AsiApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public AsiApiController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET /api/asiapi/{hayvanAdi} — Aşı geçmişi ve yaklaşan aşılar (LINQ filtre)
        [HttpGet("{hayvanAdi}")]
        public async Task<ActionResult<IEnumerable<AsiDto>>> GetByHayvanAdi(string hayvanAdi)
        {
            var bugun = DateTime.Today;

            var kayitlar = await _db.AsiKayitlari
                .Include(a => a.Hayvan)
                .Where(a => a.Hayvan != null &&
                            a.Hayvan.Isim.ToLower() == hayvanAdi.ToLower())
                .OrderByDescending(a => a.YapilanTarih)
                .Select(a => new AsiDto
                {
                    Id = a.Id,
                    HayvanIsim = a.Hayvan != null ? a.Hayvan.Isim : "",
                    AsiAdi = a.AsiAdi,
                    YapilanTarih = a.YapilanTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    UygulayanHekim = a.UygulayanHekim,
                    YaklasiYor = a.SonrakiDozTarihi.HasValue &&
                                 a.SonrakiDozTarihi.Value >= bugun &&
                                 a.SonrakiDozTarihi.Value <= bugun.AddDays(30)
                })
                .ToListAsync();

            if (!kayitlar.Any())
                return NotFound(new { message = $"'{hayvanAdi}' adlı hayvana ait aşı kaydı bulunamadı." });

            return Ok(kayitlar);
        }

        // GET /api/asiapi/yaklasan — 30 gün içindeki tüm aşılar
        [HttpGet("yaklasan")]
        public async Task<ActionResult<IEnumerable<AsiDto>>> GetYaklasan()
        {
            var bugun = DateTime.Today;
            var otuzGunSonra = bugun.AddDays(30);

            var kayitlar = await _db.AsiKayitlari
                .Include(a => a.Hayvan)
                .Where(a => a.SonrakiDozTarihi.HasValue &&
                            a.SonrakiDozTarihi.Value >= bugun &&
                            a.SonrakiDozTarihi.Value <= otuzGunSonra)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new AsiDto
                {
                    Id = a.Id,
                    HayvanIsim = a.Hayvan != null ? a.Hayvan.Isim : "",
                    AsiAdi = a.AsiAdi,
                    YapilanTarih = a.YapilanTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    UygulayanHekim = a.UygulayanHekim,
                    YaklasiYor = true
                })
                .ToListAsync();

            return Ok(kayitlar);
        }
    }
}
