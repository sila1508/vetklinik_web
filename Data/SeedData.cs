using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models;

namespace VetClinic.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // Rolleri oluştur
            string[] roles = { "Admin", "Veteriner", "Uye" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // Admin kullanıcı oluştur
            var adminEmail = "ogrencinumarasi@sakarya.edu.tr";
            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    AdSoyad = "Admin Kullanıcı",
                    EmailConfirmed = true,
                    McpApiToken = "pawcare-admin-token-2026"
                };
                var result = await userManager.CreateAsync(admin, "sau");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(admin, "Admin");
            }
            else if (string.IsNullOrEmpty(admin.McpApiToken))
            {
                admin.McpApiToken = "pawcare-admin-token-2026";
                await userManager.UpdateAsync(admin);
            }

            // Daha önce oluşturulmuş veritabanlarında eski doktor adı/e-postası varsa yeni değerlere taşınır
            const string eskiVetEmail = "drkoce@sakarya.edu.tr";
            const string yeniVetEmail = "fatmayilmaz@sakarya.edu.tr";
            var eskiVet = await userManager.FindByEmailAsync(eskiVetEmail);
            if (eskiVet != null && await userManager.FindByEmailAsync(yeniVetEmail) == null)
            {
                await userManager.SetUserNameAsync(eskiVet, yeniVetEmail);
                await userManager.SetEmailAsync(eskiVet, yeniVetEmail);
                eskiVet.AdSoyad = "Dr. Fatma Yılmaz";
                await userManager.UpdateAsync(eskiVet);
            }
            foreach (var hk in context.Hekimler.Where(x => x.AdSoyad == "Dr. Ayşe Koçe" || x.Email == eskiVetEmail).ToList())
            {
                hk.AdSoyad = "Dr. Fatma Yılmaz";
                hk.Email = yeniVetEmail;
            }
            foreach (var hk in context.Hekimler.Where(x => x.AdSoyad == "Dr. Mehmet Demir" || x.Email == "mdemir@pawcare.tr").ToList())
            {
                hk.AdSoyad = "Dr. Oğuz Güven";
                hk.Email = "oguzguven@pawcare.tr";
            }
            foreach (var ak in context.AsiKayitlari.Where(x => x.UygulayanHekim == "Dr. Ayşe Koçe").ToList())
                ak.UygulayanHekim = "Dr. Fatma Yılmaz";
            await context.SaveChangesAsync();

            // Demo Veteriner kullanıcı
            var vetEmail = "fatmayilmaz@sakarya.edu.tr";
            var vetUser = await userManager.FindByEmailAsync(vetEmail);
            if (vetUser == null)
            {
                vetUser = new ApplicationUser
                {
                    UserName = vetEmail,
                    Email = vetEmail,
                    AdSoyad = "Dr. Fatma Yılmaz",
                    EmailConfirmed = true,
                    McpApiToken = "pawcare-vet-token-2026"
                };
                var result = await userManager.CreateAsync(vetUser, "Vet123!");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(vetUser, "Veteriner");
            }
            else if (string.IsNullOrEmpty(vetUser.McpApiToken))
            {
                vetUser.McpApiToken = "pawcare-vet-token-2026";
                await userManager.UpdateAsync(vetUser);
            }

            // Demo Üye
            var uyeEmail = "demo@sakarya.edu.tr";
            var uye = await userManager.FindByEmailAsync(uyeEmail);
            if (uye == null)
            {
                uye = new ApplicationUser
                {
                    UserName = uyeEmail,
                    Email = uyeEmail,
                    AdSoyad = "Demo Kullanıcı",
                    EmailConfirmed = true,
                    McpApiToken = "pawcare-demo-token-2026"
                };
                var result = await userManager.CreateAsync(uye, "Demo123!");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(uye, "Uye");
            }
            else if (string.IsNullOrEmpty(uye.McpApiToken))
            {
                uye.McpApiToken = "pawcare-demo-token-2026";
                await userManager.UpdateAsync(uye);
            }

            // Klinik, Hizmet, Hekim ve Müsaitlik verisi
            if (!await context.Klinikler.AnyAsync())
            {
                var klinik = new Klinik
                {
                    Ad = "PawCare Veteriner Kliniği",
                    Adres = "Atatürk Cad. No:42, Adapazarı/Sakarya",
                    Telefon = "0264 123 45 67",
                    AcilisSaati = new TimeOnly(8, 0),
                    KapanisSaati = new TimeOnly(19, 0)
                };
                context.Klinikler.Add(klinik);
                await context.SaveChangesAsync();

                // Hizmetler
                var hizmetler = new List<Hizmet>
                {
                    new() { KlinikId = klinik.Id, Ad = "Genel Muayene", SureDakika = 30, Ucret = 350 },
                    new() { KlinikId = klinik.Id, Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 200 },
                    new() { KlinikId = klinik.Id, Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 1500 },
                    new() { KlinikId = klinik.Id, Ad = "Diş Temizliği", SureDakika = 60, Ucret = 800 },
                    new() { KlinikId = klinik.Id, Ad = "Tıraş & Bakım", SureDakika = 45, Ucret = 400 },
                    new() { KlinikId = klinik.Id, Ad = "Kan Tahlili", SureDakika = 20, Ucret = 600 },
                };
                context.Hizmetler.AddRange(hizmetler);
                await context.SaveChangesAsync();

                // Hekimler
                var hekim1 = new Hekim
                {
                    KlinikId = klinik.Id,
                    UserId = vetUser?.Id,
                    AdSoyad = "Dr. Fatma Yılmaz",
                    UzmanlikAlanlari = "Küçük Hayvan, Dermatoloji",
                    Email = vetEmail
                };
                var hekim2 = new Hekim
                {
                    KlinikId = klinik.Id,
                    AdSoyad = "Dr. Oğuz Güven",
                    UzmanlikAlanlari = "Egzotik Hayvan, Cerrahi",
                    Email = "oguzguven@pawcare.tr"
                };
                context.Hekimler.AddRange(hekim1, hekim2);
                await context.SaveChangesAsync();

                // Hekimlerin verebildiği hizmetler
                var hekimHizmetler = new List<HekimHizmet>
                {
                    new() { HekimId = hekim1.Id, HizmetId = hizmetler[0].Id }, // Genel Muayene
                    new() { HekimId = hekim1.Id, HizmetId = hizmetler[1].Id }, // Aşı Uygulaması
                    new() { HekimId = hekim1.Id, HizmetId = hizmetler[4].Id }, // Tıraş & Bakım
                    new() { HekimId = hekim1.Id, HizmetId = hizmetler[5].Id }, // Kan Tahlili

                    new() { HekimId = hekim2.Id, HizmetId = hizmetler[0].Id }, // Genel Muayene
                    new() { HekimId = hekim2.Id, HizmetId = hizmetler[2].Id }, // Kısırlaştırma
                    new() { HekimId = hekim2.Id, HizmetId = hizmetler[3].Id }, // Diş Temizliği
                    new() { HekimId = hekim2.Id, HizmetId = hizmetler[5].Id }, // Kan Tahlili
                };
                context.HekimHizmetler.AddRange(hekimHizmetler);
                await context.SaveChangesAsync();

                // Müsaitlikler
                var gunler = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
                foreach (var gun in gunler)
                {
                    context.HekimMusaitlikler.Add(new HekimMusaitlik
                    {
                        HekimId = hekim1.Id,
                        Gun = gun,
                        BaslangicSaati = new TimeOnly(9, 0),
                        BitisSaati = new TimeOnly(17, 0)
                    });
                    context.HekimMusaitlikler.Add(new HekimMusaitlik
                    {
                        HekimId = hekim2.Id,
                        Gun = gun,
                        BaslangicSaati = new TimeOnly(10, 0),
                        BitisSaati = new TimeOnly(18, 0)
                    });
                }
                await context.SaveChangesAsync();

                // Demo üye için örnek evcil hayvan ve aşı kayıtları
                if (uye != null && !await context.Hayvanlar.AnyAsync())
                {
                    var pamuk = new Hayvan
                    {
                        SahipId = uye.Id,
                        Isim = "Pamuk",
                        Tur = "Kedi",
                        Irk = "British Shorthair",
                        DogumTarihi = new DateTime(2023, 5, 12),
                        Kilo = 4.2,
                        Cinsiyet = "Dişi",
                        Notlar = "Düzenli takip hastası"
                    };
                    var karabas = new Hayvan
                    {
                        SahipId = uye.Id,
                        Isim = "Karabaş",
                        Tur = "Köpek",
                        Irk = "Golden Retriever",
                        DogumTarihi = new DateTime(2021, 9, 3),
                        Kilo = 26.5,
                        Cinsiyet = "Erkek",
                        Notlar = "Aşıları düzenli yapılıyor"
                    };
                    context.Hayvanlar.AddRange(pamuk, karabas);
                    await context.SaveChangesAsync();

                    context.AsiKayitlari.AddRange(
                        new AsiKaydi
                        {
                            HayvanId = pamuk.Id,
                            AsiAdi = "Kuduz Aşısı",
                            YapilanTarih = DateTime.Today.AddMonths(-11).AddDays(-15),
                            SonrakiDozTarihi = DateTime.Today.AddDays(15),
                            UygulayanHekim = "Dr. Fatma Yılmaz",
                            Notlar = "Yıllık tekrar dozu yaklaşıyor"
                        },
                        new AsiKaydi
                        {
                            HayvanId = pamuk.Id,
                            AsiAdi = "Karma Aşı",
                            YapilanTarih = DateTime.Today.AddMonths(-2),
                            SonrakiDozTarihi = DateTime.Today.AddMonths(10),
                            UygulayanHekim = "Dr. Fatma Yılmaz",
                            Notlar = "Sorunsuz uygulandı"
                        },
                        new AsiKaydi
                        {
                            HayvanId = karabas.Id,
                            AsiAdi = "İç-Dış Parazit",
                            YapilanTarih = DateTime.Today.AddMonths(-2),
                            SonrakiDozTarihi = DateTime.Today.AddDays(10),
                            UygulayanHekim = "Dr. Fatma Yılmaz"
                        }
                    );

                    var gecmisRandevu = new Randevu
                    {
                        HayvanId = pamuk.Id,
                        HekimId = hekim1.Id,
                        HizmetId = hizmetler[0].Id,
                        SahipId = uye.Id,
                        RandevuTarihi = DateTime.Today.AddDays(-7).AddHours(10),
                        Durum = RandevuDurumu.Tamamlandi,
                        SahipNotu = "Rutin kontrol"
                    };
                    context.Randevular.Add(gecmisRandevu);
                    await context.SaveChangesAsync();

                    context.MuayeneNotlari.Add(new MuayeneNotu
                    {
                        RandevuId = gecmisRandevu.Id,
                        Teshis = "Genel sağlık durumu iyi",
                        Tedavi = "Koruyucu bakım önerildi",
                        Not = "Ateş ve nabız normal aralıkta."
                    });
                    await context.SaveChangesAsync();
                }
            }
        }
    }
}
