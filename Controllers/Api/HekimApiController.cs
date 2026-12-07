using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.DTOs;
using VetClinic.Models;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class HekimApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public HekimApiController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET /api/hekimapi — Tüm aktif hekimler
        [HttpGet]
        public async Task<ActionResult<IEnumerable<HekimDto>>> GetAll()
        {
            var hekimler = await _db.Hekimler
                .Include(h => h.Klinik)
                .Where(h => h.Aktif)
                .Select(h => new HekimDto
                {
                    Id = h.Id,
                    AdSoyad = h.AdSoyad,
                    UzmanlikAlanlari = h.UzmanlikAlanlari,
                    Email = h.Email,
                    KlinikAd = h.Klinik != null ? h.Klinik.Ad : "",
                    Aktif = h.Aktif
                })
                .ToListAsync();

            return Ok(hekimler);
        }

        // GET /api/hekimapi/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<HekimDto>> GetById(int id)
        {
            var hekim = await _db.Hekimler
                .Include(h => h.Klinik)
                .Where(h => h.Id == id)
                .Select(h => new HekimDto
                {
                    Id = h.Id,
                    AdSoyad = h.AdSoyad,
                    UzmanlikAlanlari = h.UzmanlikAlanlari,
                    Email = h.Email,
                    KlinikAd = h.Klinik != null ? h.Klinik.Ad : "",
                    Aktif = h.Aktif
                })
                .FirstOrDefaultAsync();

            if (hekim == null) return NotFound(new { message = "Hekim bulunamadı." });
            return Ok(hekim);
        }

        // GET /api/hekimapi/musait?tarih=2026-01-15&hizmetId=1
        // LINQ ile filtreleme — ödev gereksinimi
        [HttpGet("musait")]
        public async Task<ActionResult<IEnumerable<HekimMusaitlikDto>>> GetMusait(
            [FromQuery] DateTime tarih,
            [FromQuery] int hizmetId)
        {
            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return NotFound(new { message = "Hizmet bulunamadı." });

            var gun = tarih.DayOfWeek;

            // LINQ ile filtreleme
            var musaitHekimler = await _db.HekimMusaitlikler
                .Include(m => m.Hekim)
                .Where(m => m.Gun == gun && m.Hekim != null && m.Hekim.Aktif)
                .Where(m => m.BitisSaati >= m.BaslangicSaati.AddMinutes(hizmet.SureDakika))
                .Select(m => new HekimMusaitlikDto
                {
                    HekimId = m.HekimId,
                    HekimAd = m.Hekim != null ? m.Hekim.AdSoyad : "",
                    Gun = m.Gun.ToString(),
                    BaslangicSaati = m.BaslangicSaati.ToString("HH:mm"),
                    BitisSaati = m.BitisSaati.ToString("HH:mm")
                })
                .ToListAsync();

            return Ok(musaitHekimler);
        }
    }
}
