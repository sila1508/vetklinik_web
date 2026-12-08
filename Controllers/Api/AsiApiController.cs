using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.DTOs;
using VetClinic.Services;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = "ApiOrCookie")]
    public class AsiApiController : ControllerBase
    {
        private readonly IAsiService _asiService;

        public AsiApiController(IAsiService asiService)
        {
            _asiService = asiService;
        }

        // GET /api/asiapi/{hayvanAdi} — Aşı geçmişi ve yaklaşan aşılar (yalnızca yetkili kullanıcı verisi)
        [HttpGet("{hayvanAdi}")]
        public async Task<ActionResult<IEnumerable<AsiDto>>> GetByHayvanAdi(string hayvanAdi)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isStaff = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            var kayitlar = await _asiService.GetByHayvanAdiAsync(hayvanAdi, userId, isStaff);

            if (!kayitlar.Any())
                return NotFound(new { message = $"'{hayvanAdi}' adlı hayvana ait erişilebilir aşı kaydı bulunamadı." });

            return Ok(kayitlar);
        }

        // GET /api/asiapi/yaklasan — 30 gün içindeki aşılar
        [HttpGet("yaklasan")]
        public async Task<ActionResult<IEnumerable<AsiDto>>> GetYaklasan()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isStaff = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            var kayitlar = await _asiService.GetYaklasanAsilarAsync(userId, isStaff);
            return Ok(kayitlar);
        }
    }
}
