using System.ComponentModel;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetClinic.Data;
using VetClinic.DTOs;
using VetClinic.Services;

namespace VetClinic.Mcp
{
    [McpServerToolType]
    public class VetClinicMcpTools
    {
        private readonly ApplicationDbContext _db;
        private readonly IRandevuService _randevuService;
        private readonly IAsiService _asiService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public VetClinicMcpTools(
            ApplicationDbContext db,
            IRandevuService randevuService,
            IAsiService asiService,
            IHttpContextAccessor httpContextAccessor)
        {
            _db = db;
            _randevuService = randevuService;
            _asiService = asiService;
            _httpContextAccessor = httpContextAccessor;
        }

        private (string? UserId, bool IsStaff) GetCallerContext()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return (null, false);

            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var isStaff = user.IsInRole("Admin") || user.IsInRole("Veteriner");
            return (userId, isStaff);
        }

        /// <summary>
        /// Belirtilen hizmet ve tarihe göre müsait hekimleri ve boş saatleri listeler.
        /// </summary>
        [McpServerTool, Description("Verilen tarih ve hizmet ID'sine göre o hizmeti verebilen müsait hekimleri ve boş randevu saatlerini döndürür.")]
        public async Task<string> uygun_saatler(
            [Description("Hizmet ID numarası")] int hizmetId,
            [Description("Randevu tarihi (yyyy-MM-dd formatında)")] string tarih)
        {
            var (userId, _) = GetCallerContext();
            if (string.IsNullOrEmpty(userId))
                return "Yetkilendirme hatası: Bu aracı kullanmak için geçerli bir kimlik doğrulaması gerekir.";

            if (!DateTime.TryParse(tarih, out var tarihDt))
                return "Hata: Geçersiz tarih formatı. 'yyyy-MM-dd' kullanın.";

            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null || !hizmet.Aktif)
                return $"Hata: {hizmetId} ID'li aktif hizmet bulunamadı.";

            var uygunHekimler = await _randevuService.MusaitHekimleriGetirAsync(tarihDt, hizmetId);
            if (!uygunHekimler.Any())
                return "Bu tarihte seçilen hizmet için müsait hekim/saat bulunamadı.";

            var sonuclar = new List<string>
            {
                $"📅 {tarihDt:dd.MM.yyyy} tarihi için '{hizmet.Ad}' hizmeti ({hizmet.SureDakika} dk) uygun saatler:\n"
            };

            foreach (var h in uygunHekimler)
            {
                sonuclar.Add($"👨‍⚕️ [HekimId: {h.HekimId}] {h.HekimAd}: {string.Join(", ", h.MusaitSaatler)}");
            }

            return string.Join("\n", sonuclar);
        }

        /// <summary>
        /// Oturum açmış kullanıcının kendi evcil hayvanının aşı geçmişini ve yaklaşan aşılarını döndürür.
        /// </summary>
        [McpServerTool, Description("Oturum açmış kullanıcının evcil hayvanının adına göre aşı geçmişini ve yaklaşan aşılarını getirir.")]
        public async Task<string> asi_takvimi(
            [Description("Evcil hayvanın adı")] string hayvanAdi)
        {
            var (userId, isStaff) = GetCallerContext();
            if (string.IsNullOrEmpty(userId))
                return "Yetkilendirme hatası: Bu aracı kullanmak için geçerli bir kimlik doğrulaması gerekir.";

            var kayitlar = await _asiService.GetByHayvanAdiAsync(hayvanAdi, userId, isStaff);

            if (!kayitlar.Any())
                return $"Size ait '{hayvanAdi}' adlı hayvana ait aşı kaydı bulunamadı.";

            var sb = new StringBuilder();
            sb.AppendLine($"🐾 {hayvanAdi} - Aşı Takvimi\n");
            sb.AppendLine("📋 Aşı Geçmişi:");

            foreach (var k in kayitlar)
            {
                sb.AppendLine($"  • {k.AsiAdi} — Yapılan: {k.YapilanTarih:dd.MM.yyyy}" +
                              (k.SonrakiDozTarihi.HasValue ? $" | Sonraki: {k.SonrakiDozTarihi.Value:dd.MM.yyyy}" : ""));
            }

            var yaklasiyor = kayitlar.Where(k => k.YaklasiYor).ToList();
            if (yaklasiyor.Any())
            {
                sb.AppendLine("\n⚠️ Yaklaşan Aşılar (30 gün içinde):");
                foreach (var k in yaklasiyor)
                    sb.AppendLine($"  🔔 {k.AsiAdi} — {k.SonrakiDozTarihi!.Value:dd.MM.yyyy}");
            }
            else
            {
                sb.AppendLine("\n✅ 30 gün içinde yaklaşan aşı yok.");
            }

            return sb.ToString();
        }

        /// <summary>
        /// Oturum açmış kullanıcının kendi evcil hayvanı için yeni randevu oluşturur (Bekliyor durumunda).
        /// </summary>
        [McpServerTool, Description("Oturum açmış kullanıcının kendi hayvanı için 'Bekliyor' durumunda yeni randevu oluşturur. Çakışma veya kural ihlali varsa nedenini açıklar.")]
        public async Task<string> randevu_olustur(
            [Description("Hayvan ID numarası")] int hayvanId,
            [Description("Hekim ID numarası")] int hekimId,
            [Description("Hizmet ID numarası")] int hizmetId,
            [Description("Randevu tarihi ve saati (yyyy-MM-dd HH:mm formatında)")] string tarihSaat,
            [Description("Ek not (opsiyonel)")] string? not = null)
        {
            var (userId, isStaff) = GetCallerContext();
            if (string.IsNullOrEmpty(userId))
                return "Yetkilendirme hatası: Randevu oluşturmak için geçerli bir kimlik doğrulaması gerekir.";

            if (!DateTime.TryParse(tarihSaat, out var tarihDt))
                return "Hata: Geçersiz tarih/saat formatı. 'yyyy-MM-dd HH:mm' kullanın.";

            var isAdmin = _httpContextAccessor.HttpContext?.User.IsInRole("Admin") == true;
            var dto = new RandevuOlusturDto
            {
                HayvanId = hayvanId,
                HekimId = hekimId,
                HizmetId = hizmetId,
                RandevuTarihi = tarihDt,
                SahipNotu = not
            };

            var (basarili, mesaj) = await _randevuService.RandevuOlusturAsync(dto, userId, isAdmin);

            if (basarili)
                return $"✅ {mesaj}\n📌 Randevu 'Bekliyor' durumunda oluşturuldu. Veteriner/Admin onayı bekleniyor.";

            return $"❌ Randevu oluşturulamadı: {mesaj}";
        }

        /// <summary>
        /// Oturum açmış kullanıcının kendi evcil hayvanlarını listeler.
        /// </summary>
        [McpServerTool, Description("Oturum açmış kullanıcının sistemde kayıtlı kendi evcil hayvanlarını ve ID bilgilerini listeler.")]
        public async Task<string> hayvanlarim()
        {
            var (userId, isStaff) = GetCallerContext();
            if (string.IsNullOrEmpty(userId))
                return "Yetkilendirme hatası: Bu aracı kullanmak için geçerli bir kimlik doğrulaması gerekir.";

            var query = _db.Hayvanlar.AsQueryable();
            if (!isStaff)
                query = query.Where(h => h.SahipId == userId);

            var hayvanlar = await query.OrderBy(h => h.Isim).ToListAsync();
            if (!hayvanlar.Any())
                return "Kayıtlı evcil hayvanınız bulunmamaktadır.";

            var sb = new StringBuilder("🐾 Kayıtlı Evcil Hayvanlar:\n");
            foreach (var h in hayvanlar)
            {
                sb.AppendLine($"  • [ID: {h.Id}] {h.Isim} ({h.Tur}{(string.IsNullOrEmpty(h.Irk) ? "" : $" - {h.Irk}")})");
            }
            return sb.ToString();
        }
    }
}
