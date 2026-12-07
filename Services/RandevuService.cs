using Microsoft.EntityFrameworkCore;
using VetClinic.DTOs;
using VetClinic.Models;

namespace VetClinic.Services
{
    public interface IRandevuService
    {
        Task<(bool Basarili, string Mesaj)> RandevuOlusturAsync(RandevuOlusturDto dto, string sahipId);
        Task<bool> CakismaVarMiAsync(int hekimId, DateTime randevuTarihi, int hizmetSureDakika, int? mevcutRandevuId = null);
        Task<List<string>> MusaitSaatleriGetirAsync(int hekimId, int hizmetId, DateTime tarih);
    }

    public class RandevuService : IRandevuService
    {
        private readonly Data.ApplicationDbContext _db;

        public RandevuService(Data.ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<bool> CakismaVarMiAsync(int hekimId, DateTime randevuTarihi, int hizmetSureDakika, int? mevcutRandevuId = null)
        {
            var yeniBaslangic = randevuTarihi;
            var yeniBitis = randevuTarihi.AddMinutes(hizmetSureDakika);

            var mevcutRandevular = await _db.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.HekimId == hekimId
                         && r.Durum != RandevuDurumu.IptalEdildi
                         && r.Durum != RandevuDurumu.Reddedildi
                         && (mevcutRandevuId == null || r.Id != mevcutRandevuId))
                .ToListAsync();

            foreach (var r in mevcutRandevular)
            {
                var sure = r.Hizmet?.SureDakika ?? 30;
                var mevBaslangic = r.RandevuTarihi;
                var mevBitis = r.RandevuTarihi.AddMinutes(sure);

                if (yeniBaslangic < mevBitis && yeniBitis > mevBaslangic)
                    return true;
            }
            return false;
        }

        public async Task<(bool Basarili, string Mesaj)> RandevuOlusturAsync(RandevuOlusturDto dto, string sahipId)
        {
            var hizmet = await _db.Hizmetler.FindAsync(dto.HizmetId);
            if (hizmet == null) return (false, "Hizmet bulunamadı.");

            var hekim = await _db.Hekimler.FindAsync(dto.HekimId);
            if (hekim == null || !hekim.Aktif) return (false, "Hekim bulunamadı.");

            // Çakışma kontrolü
            if (await CakismaVarMiAsync(dto.HekimId, dto.RandevuTarihi, hizmet.SureDakika))
                return (false, $"Seçilen saat ({dto.RandevuTarihi:HH:mm}) dolu. Lütfen başka bir saat seçin.");

            // Müsaitlik kontrolü
            var musaitlik = _db.HekimMusaitlikler.FirstOrDefault(m =>
                m.HekimId == dto.HekimId &&
                m.Gun == dto.RandevuTarihi.DayOfWeek &&
                m.BaslangicSaati <= TimeOnly.FromDateTime(dto.RandevuTarihi) &&
                m.BitisSaati >= TimeOnly.FromDateTime(dto.RandevuTarihi).AddMinutes(hizmet.SureDakika));

            if (musaitlik == null)
                return (false, "Hekim bu tarih/saatte müsait değil.");

            var randevu = new Randevu
            {
                HayvanId = dto.HayvanId,
                HekimId = dto.HekimId,
                HizmetId = dto.HizmetId,
                SahipId = sahipId,
                RandevuTarihi = dto.RandevuTarihi,
                Durum = RandevuDurumu.Bekliyor,
                SahipNotu = dto.SahipNotu
            };

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();
            return (true, $"Randevu başarıyla oluşturuldu. (ID: {randevu.Id})");
        }

        public async Task<List<string>> MusaitSaatleriGetirAsync(int hekimId, int hizmetId, DateTime tarih)
        {
            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return new List<string>();

            var musaitlik = _db.HekimMusaitlikler.FirstOrDefault(m =>
                m.HekimId == hekimId && m.Gun == tarih.DayOfWeek);

            if (musaitlik == null) return new List<string>();

            var saatler = new List<string>();
            var simdikiSaat = musaitlik.BaslangicSaati;
            var bitisSaati = musaitlik.BitisSaati;

            while (simdikiSaat.AddMinutes(hizmet.SureDakika) <= bitisSaati)
            {
                var randevuTarihi = tarih.Date.Add(simdikiSaat.ToTimeSpan());
                if (!await CakismaVarMiAsync(hekimId, randevuTarihi, hizmet.SureDakika))
                    saatler.Add(simdikiSaat.ToString("HH:mm"));
                simdikiSaat = simdikiSaat.AddMinutes(30);
            }

            return saatler;
        }
    }
}
