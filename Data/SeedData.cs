using Microsoft.AspNetCore.Identity;
using VetClinic.Data;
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
            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    AdSoyad = "Admin Kullanıcı",
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(admin, "sau");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(admin, "Admin");
            }

            // Demo Veteriner kullanıcı
            var vetEmail = "drkoce@sakarya.edu.tr";
            ApplicationUser? vetUser = null;
            if (await userManager.FindByEmailAsync(vetEmail) == null)
            {
                vetUser = new ApplicationUser
                {
                    UserName = vetEmail,
                    Email = vetEmail,
                    AdSoyad = "Dr. Ayşe Koçe",
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(vetUser, "Vet123!");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(vetUser, "Veteriner");
            }
            else
            {
                vetUser = (ApplicationUser?)await userManager.FindByEmailAsync(vetEmail);
            }

            // Demo Üye
            var uyeEmail = "demo@sakarya.edu.tr";
            if (await userManager.FindByEmailAsync(uyeEmail) == null)
            {
                var uye = new ApplicationUser
                {
                    UserName = uyeEmail,
                    Email = uyeEmail,
                    AdSoyad = "Demo Kullanıcı",
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(uye, "Demo123!");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(uye, "Uye");
            }

            // Klinik verisi
            if (!context.Klinikler.Any())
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
                    AdSoyad = "Dr. Ayşe Koçe",
                    UzmanlikAlanlari = "Küçük Hayvan, Dermatoloji",
                    Email = vetEmail
                };
                var hekim2 = new Hekim
                {
                    KlinikId = klinik.Id,
                    AdSoyad = "Dr. Mehmet Demir",
                    UzmanlikAlanlari = "Egzotik Hayvan, Cerrahi",
                    Email = "mdemir@pawcare.tr"
                };
                context.Hekimler.AddRange(hekim1, hekim2);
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
            }
        }
    }
}
