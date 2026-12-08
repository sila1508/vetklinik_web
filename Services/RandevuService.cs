using Microsoft.EntityFrameworkCore;
using VetClinic.DTOs;
using VetClinic.Models;

namespace VetClinic.Services
{
    public interface IRandevuService
    {
        Task<(bool Basarili, string Mesaj)> RandevuOlusturAsync(RandevuOlusturDto dto, string sahipId, bool isAdmin = false);
        Task<bool> CakismaVarMiAsync(int hekimId, DateTime randevuTarihi, int hizmetSureDakika, int? mevcutRandevuId = null);
        Task<List<string>> MusaitSaatleriGetirAsync(int hekimId, int hizmetId, DateTime tarih);
        Task<List<HekimMusaitlikDto>> MusaitHekimleriGetirAsync(DateTime tarih, int hizmetId);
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
                         && r.RandevuTarihi.Date == randevuTarihi.Date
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

        public async Task<(bool Basarili, string Mesaj)> RandevuOlusturAsync(RandevuOlusturDto dto, string sahipId, bool isAdmin = false)
        {
            if (dto.RandevuTarihi <= DateTime.Now)
                return (false, "Geçmiş bir tarih veya saat için randevu oluşturulamaz.");

            var hayvan = await _db.Hayvanlar.FindAsync(dto.HayvanId);
            if (hayvan == null)
                return (false, "Evcil hayvan bulunamadı.");

            if (!isAdmin && hayvan.SahipId != sahipId)
                return (false, "Sadece kendi evcil hayvanınız için randevu oluşturabilirsiniz.");

            var hizmet = await _db.Hizmetler
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.Id == dto.HizmetId);
            if (hizmet == null || !hizmet.Aktif)
                return (false, "Seçilen hizmet bulunamadı veya aktif değil.");

            var hekim = await _db.Hekimler
                .Include(h => h.Klinik)
                .Include(h => h.HekimHizmetler)
                .FirstOrDefaultAsync(h => h.Id == dto.HekimId);
            if (hekim == null || !hekim.Aktif)
                return (false, "Seçilen hekim bulunamadı veya aktif değil.");

            if (hekim.Klinik == null || !hekim.Klinik.Aktif || hizmet.Klinik == null || !hizmet.Klinik.Aktif)
                return (false, "İlgili klinik şu anda aktif değil.");

            if (hekim.KlinikId != hizmet.KlinikId)
                return (false, "Seçilen hekim ile hizmet aynı kliniğe ait olmalıdır.");

            if (!hekim.HekimHizmetler.Any(hh => hh.HizmetId == dto.HizmetId))
                return (false, $"{hekim.AdSoyad} '{hizmet.Ad}' hizmetini vermemektedir.");

            var baslangicSaat = TimeOnly.FromDateTime(dto.RandevuTarihi);
            var bitisSaat = baslangicSaat.AddMinutes(hizmet.SureDakika);

            if (baslangicSaat < hekim.Klinik.AcilisSaati || bitisSaat > hekim.Klinik.KapanisSaati)
                return (false, $"Seçilen saat kliniğin çalışma saatleri ({hekim.Klinik.AcilisSaati:HH:mm} - {hekim.Klinik.KapanisSaati:HH:mm}) dışındadır.");

            // Hekim müsaitlik kontrolü
            var musaitlikler = await _db.HekimMusaitlikler
                .Where(m => m.HekimId == dto.HekimId && m.Gun == dto.RandevuTarihi.DayOfWeek)
                .ToListAsync();

            var musaitMi = musaitlikler.Any(m =>
                m.BaslangicSaati <= baslangicSaat &&
                m.BitisSaati >= bitisSaat);

            if (!musaitMi)
                return (false, "Hekim bu tarih/saatte müsait değil.");

            // Çakışma kontrolü (hizmet süresi dahil)
            if (await CakismaVarMiAsync(dto.HekimId, dto.RandevuTarihi, hizmet.SureDakika))
                return (false, $"Seçilen saat ({dto.RandevuTarihi:HH:mm}) dolu. Lütfen başka bir saat seçin.");

            var randevu = new Randevu
            {
                HayvanId = dto.HayvanId,
                HekimId = dto.HekimId,
                HizmetId = dto.HizmetId,
                SahipId = hayvan.SahipId,
                RandevuTarihi = dto.RandevuTarihi,
                Durum = RandevuDurumu.Bekliyor,
                SahipNotu = dto.SahipNotu?.Trim()
            };

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();
            return (true, $"Randevu başarıyla oluşturuldu. (ID: {randevu.Id})");
        }

        public async Task<List<string>> MusaitSaatleriGetirAsync(int hekimId, int hizmetId, DateTime tarih)
        {
            if (tarih.Date < DateTime.Today)
                return new List<string>();

            var hizmet = await _db.Hizmetler
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
            if (hizmet == null || hizmet.Klinik == null || !hizmet.Klinik.Aktif)
                return new List<string>();

            var hekim = await _db.Hekimler
                .Include(h => h.Klinik)
                .Include(h => h.HekimHizmetler)
                .FirstOrDefaultAsync(h => h.Id == hekimId && h.Aktif);
            if (hekim == null || hekim.Klinik == null || !hekim.Klinik.Aktif)
                return new List<string>();

            if (hekim.KlinikId != hizmet.KlinikId)
                return new List<string>();

            if (!hekim.HekimHizmetler.Any(hh => hh.HizmetId == hizmetId))
                return new List<string>();

            var musaitlikler = await _db.HekimMusaitlikler
                .Where(m => m.HekimId == hekimId && m.Gun == tarih.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati)
                .ToListAsync();

            if (!musaitlikler.Any())
                return new List<string>();

            var saatler = new SortedSet<TimeOnly>();
            var simdi = DateTime.Now;

            foreach (var musaitlik in musaitlikler)
            {
                var etkinBaslangic = musaitlik.BaslangicSaati > hekim.Klinik.AcilisSaati
                    ? musaitlik.BaslangicSaati
                    : hekim.Klinik.AcilisSaati;
                var etkinBitis = musaitlik.BitisSaati < hekim.Klinik.KapanisSaati
                    ? musaitlik.BitisSaati
                    : hekim.Klinik.KapanisSaati;

                var simdikiSaat = etkinBaslangic;
                while (simdikiSaat.AddMinutes(hizmet.SureDakika) <= etkinBitis)
                {
                    var randevuTarihi = tarih.Date.Add(simdikiSaat.ToTimeSpan());
                    if (randevuTarihi > simdi && !await CakismaVarMiAsync(hekimId, randevuTarihi, hizmet.SureDakika))
                    {
                        saatler.Add(simdikiSaat);
                    }
                    var sonraki = simdikiSaat.AddMinutes(30);
                    if (sonraki <= simdikiSaat) break;
                    simdikiSaat = sonraki;
                }
            }

            return saatler.Select(s => s.ToString("HH:mm")).ToList();
        }

        public async Task<List<HekimMusaitlikDto>> MusaitHekimleriGetirAsync(DateTime tarih, int hizmetId)
        {
            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null || !hizmet.Aktif)
                return new List<HekimMusaitlikDto>();

            var gun = tarih.DayOfWeek;
            var hekimler = await _db.Hekimler
                .Include(h => h.Musaitlikler)
                .Include(h => h.HekimHizmetler)
                .Where(h => h.Aktif
                         && h.KlinikId == hizmet.KlinikId
                         && h.HekimHizmetler.Any(hh => hh.HizmetId == hizmetId)
                         && h.Musaitlikler.Any(m => m.Gun == gun))
                .ToListAsync();

            var sonuc = new List<HekimMusaitlikDto>();
            foreach (var hekim in hekimler)
            {
                var uygunSaatler = await MusaitSaatleriGetirAsync(hekim.Id, hizmetId, tarih);
                if (!uygunSaatler.Any()) continue;

                var gunMusaitlikleri = hekim.Musaitlikler
                    .Where(m => m.Gun == gun)
                    .OrderBy(m => m.BaslangicSaati)
                    .ToList();

                sonuc.Add(new HekimMusaitlikDto
                {
                    HekimId = hekim.Id,
                    HekimAd = hekim.AdSoyad,
                    Gun = gun.ToString(),
                    BaslangicSaati = gunMusaitlikleri.First().BaslangicSaati.ToString("HH:mm"),
                    BitisSaati = gunMusaitlikleri.Last().BitisSaati.ToString("HH:mm"),
                    MusaitSaatler = uygunSaatler
                });
            }

            return sonuc;
        }
    }
}
