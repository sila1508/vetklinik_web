using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.DTOs;

namespace VetClinic.Services
{
    public interface IAsiService
    {
        Task<List<AsiDto>> GetByHayvanAdiAsync(string hayvanAdi, string? userId, bool tumKullanicilar);
        Task<List<AsiDto>> GetYaklasanAsilarAsync(string? userId, bool tumKullanicilar);
    }

    public class AsiService : IAsiService
    {
        private readonly ApplicationDbContext _db;

        public AsiService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<List<AsiDto>> GetByHayvanAdiAsync(string hayvanAdi, string? userId, bool tumKullanicilar)
        {
            var bugun = DateTime.Today;
            var arananAd = hayvanAdi.Trim().ToLower();

            var query = _db.AsiKayitlari
                .Include(a => a.Hayvan)
                .Where(a => a.Hayvan != null && a.Hayvan.Isim.ToLower() == arananAd);

            if (!tumKullanicilar)
            {
                if (string.IsNullOrEmpty(userId))
                    return new List<AsiDto>();
                query = query.Where(a => a.Hayvan!.SahipId == userId);
            }

            return await query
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
        }

        public async Task<List<AsiDto>> GetYaklasanAsilarAsync(string? userId, bool tumKullanicilar)
        {
            var bugun = DateTime.Today;
            var otuzGunSonra = bugun.AddDays(30);

            var query = _db.AsiKayitlari
                .Include(a => a.Hayvan)
                .Where(a => a.SonrakiDozTarihi.HasValue &&
                            a.SonrakiDozTarihi.Value >= bugun &&
                            a.SonrakiDozTarihi.Value <= otuzGunSonra);

            if (!tumKullanicilar)
            {
                if (string.IsNullOrEmpty(userId))
                    return new List<AsiDto>();
                query = query.Where(a => a.Hayvan != null && a.Hayvan.SahipId == userId);
            }

            return await query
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
        }
    }
}
