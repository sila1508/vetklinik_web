using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using System.ComponentModel;
using VetClinic.Data;
using VetClinic.DTOs;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Mcp
{
    [McpServerToolType]
    public class VetClinicMcpTools
    {
        private readonly ApplicationDbContext _db;
        private readonly IRandevuService _randevuService;

        public VetClinicMcpTools(ApplicationDbContext db, IRandevuService randevuService)
        {
            _db = db;
            _randevuService = randevuService;
        }

        /// <summary>
        /// Belirtilen hizmet ve tarihe göre müsait hekimleri ve boş saatleri listeler.
        /// </summary>
        [McpServerTool, Description("Verilen tarih ve hizmet ID'sine göre müsait hekimleri ve boş randevu saatlerini döndürür.")]
        public async Task<string> uygun_saatler(
            [Description("Hizmet ID numarası")] int hizmetId,
            [Description("Randevu tarihi (yyyy-MM-dd formatında)")] string tarih)
        {
            if (!DateTime.TryParse(tarih, out var tarihDt))
                return "Hata: Geçersiz tarih formatı. 'yyyy-MM-dd' kullanın.";

            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return $"Hata: {hizmetId} ID'li hizmet bulunamadı.";

            var hekimler = await _db.Hekimler
                .Include(h => h.Musaitlikler)
                .Where(h => h.Aktif)
                .ToListAsync();

            var sonuclar = new List<string>();
            sonuclar.Add($"📅 {tarihDt:dd.MM.yyyy} tarihi için '{hizmet.Ad}' hizmeti ({hizmet.SureDakika} dk) uygun saatler:\n");

            foreach (var hekim in hekimler)
            {
                var saatler = await _randevuService.MusaitSaatleriGetirAsync(hekim.Id, hizmetId, tarihDt);
                if (saatler.Any())
                {
                    sonuclar.Add($"👨‍⚕️ {hekim.AdSoyad}: {string.Join(", ", saatler)}");
                }
            }

            if (sonuclar.Count == 1)
                return "Bu tarihte müsait hekim/saat bulunamadı.";

            return string.Join("\n", sonuclar);
        }

        /// <summary>
        /// Belirtilen hayvanın aşı geçmişini ve yaklaşan aşılarını döndürür.
        /// </summary>
        [McpServerTool, Description("Evcil hayvanın adına göre aşı geçmişini ve yaklaşan aşılarını getirir.")]
        public async Task<string> asi_takvimi(
            [Description("Evcil hayvanın adı")] string hayvanAdi)
        {
            var bugun = DateTime.Today;

            var kayitlar = await _db.AsiKayitlari
                .Include(a => a.Hayvan)
                .Where(a => a.Hayvan != null && a.Hayvan.Isim.ToLower() == hayvanAdi.ToLower())
                .OrderByDescending(a => a.YapilanTarih)
                .ToListAsync();

            if (!kayitlar.Any())
                return $"'{hayvanAdi}' adlı hayvana ait aşı kaydı bulunamadı.";

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"🐾 {hayvanAdi} - Aşı Takvimi\n");
            sb.AppendLine("📋 Aşı Geçmişi:");

            foreach (var k in kayitlar)
            {
                sb.AppendLine($"  • {k.AsiAdi} — Yapılan: {k.YapilanTarih:dd.MM.yyyy}" +
                              (k.SonrakiDozTarihi.HasValue ? $" | Sonraki: {k.SonrakiDozTarihi.Value:dd.MM.yyyy}" : ""));
            }

            var yaklasiYor = kayitlar.Where(k =>
                k.SonrakiDozTarihi.HasValue &&
                k.SonrakiDozTarihi.Value >= bugun &&
                k.SonrakiDozTarihi.Value <= bugun.AddDays(30)).ToList();

            if (yaklasiYor.Any())
            {
                sb.AppendLine("\n⚠️ Yaklaşan Aşılar (30 gün içinde):");
                foreach (var k in yaklasiYor)
                    sb.AppendLine($"  🔔 {k.AsiAdi} — {k.SonrakiDozTarihi!.Value:dd.MM.yyyy}");
            }
            else
            {
                sb.AppendLine("\n✅ 30 gün içinde yaklaşan aşı yok.");
            }

            return sb.ToString();
        }

        /// <summary>
        /// Yeni randevu oluşturur (Bekliyor durumunda). Veri yazan araç.
        /// </summary>
        [McpServerTool, Description("Belirtilen bilgilere göre 'Bekliyor' durumunda yeni randevu oluşturur. Çakışma varsa nedenini açıklar.")]
        public async Task<string> randevu_olustur(
            [Description("Hayvan ID numarası")] int hayvanId,
            [Description("Hekim ID numarası")] int hekimId,
            [Description("Hizmet ID numarası")] int hizmetId,
            [Description("Randevu tarihi ve saati (yyyy-MM-dd HH:mm formatında)")] string tarihSaat,
            [Description("Hayvan sahibinin kullanıcı ID'si")] string sahipId,
            [Description("Ek not (opsiyonel)")] string? not = null)
        {
            if (!DateTime.TryParse(tarihSaat, out var tarihDt))
                return "Hata: Geçersiz tarih/saat formatı. 'yyyy-MM-dd HH:mm' kullanın.";

            var hayvan = await _db.Hayvanlar.FindAsync(hayvanId);
            if (hayvan == null) return $"Hata: {hayvanId} ID'li hayvan bulunamadı.";
            if (hayvan.SahipId != sahipId) return "Hata: Bu hayvan belirtilen kullanıcıya ait değil.";

            var dto = new RandevuOlusturDto
            {
                HayvanId = hayvanId,
                HekimId = hekimId,
                HizmetId = hizmetId,
                RandevuTarihi = tarihDt,
                SahipNotu = not
            };

            var (basarili, mesaj) = await _randevuService.RandevuOlusturAsync(dto, sahipId);

            if (basarili)
                return $"✅ {mesaj}\n📌 Randevu 'Bekliyor' durumunda oluşturuldu. Veteriner onayı bekleniyor.";
            else
                return $"❌ Randevu oluşturulamadı: {mesaj}";
        }
    }
}
