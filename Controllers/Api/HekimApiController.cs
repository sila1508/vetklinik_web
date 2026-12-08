using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.DTOs;
using VetClinic.Services;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class HekimApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IRandevuService _randevuService;

        public HekimApiController(ApplicationDbContext db, IRandevuService randevuService)
        {
            _db = db;
            _randevuService = randevuService;
        }

        // GET /api/hekimapi — Tüm aktif hekimler
        [HttpGet]
        public async Task<ActionResult<IEnumerable<HekimDto>>> GetAll()
        {
            var hekimler = await _db.Hekimler
                .Include(h => h.Klinik)
                .Include(h => h.HekimHizmetler)
                    .ThenInclude(hh => hh.Hizmet)
                .Where(h => h.Aktif)
                .Select(h => new HekimDto
                {
                    Id = h.Id,
                    AdSoyad = h.AdSoyad,
                    UzmanlikAlanlari = h.UzmanlikAlanlari,
                    Email = h.Email,
                    KlinikAd = h.Klinik != null ? h.Klinik.Ad : "",
                    Aktif = h.Aktif,
                    VerebildigiHizmetler = h.HekimHizmetler
                        .Where(hh => hh.Hizmet != null)
                        .Select(hh => hh.Hizmet!.Ad)
                        .ToList()
                })
                .ToListAsync();

            return Ok(hekimler);
        }

        // GET /api/hekimapi/{id}
        [HttpGet("{id:int}")]
        public async Task<ActionResult<HekimDto>> GetById(int id)
        {
            var hekim = await _db.Hekimler
                .Include(h => h.Klinik)
                .Include(h => h.HekimHizmetler)
                    .ThenInclude(hh => hh.Hizmet)
                .Where(h => h.Id == id)
                .Select(h => new HekimDto
                {
                    Id = h.Id,
                    AdSoyad = h.AdSoyad,
                    UzmanlikAlanlari = h.UzmanlikAlanlari,
                    Email = h.Email,
                    KlinikAd = h.Klinik != null ? h.Klinik.Ad : "",
                    Aktif = h.Aktif,
                    VerebildigiHizmetler = h.HekimHizmetler
                        .Where(hh => hh.Hizmet != null)
                        .Select(hh => hh.Hizmet!.Ad)
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (hekim == null) return NotFound(new { message = "Hekim bulunamadı." });
            return Ok(hekim);
        }

        // GET /api/hekimapi/musait?tarih=2026-12-15&hizmetId=1
        // Belirli tarih ve hizmet için uygun hekim ve boş saatleri döndürür (çakışma + yetkinlik kontrolü)
        [HttpGet("musait")]
        public async Task<ActionResult<IEnumerable<HekimMusaitlikDto>>> GetMusait(
            [FromQuery] DateTime? tarih,
            [FromQuery] int hizmetId)
        {
            if (!tarih.HasValue)
                return BadRequest(new { message = "Geçerli bir tarih parametresi gereklidir." });

            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null || !hizmet.Aktif)
                return NotFound(new { message = "Hizmet bulunamadı." });

            var musaitHekimler = await _randevuService.MusaitHekimleriGetirAsync(tarih.Value, hizmetId);
            return Ok(musaitHekimler);
        }
    }
}
