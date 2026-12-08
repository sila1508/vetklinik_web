using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models;

namespace VetClinic.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Klinik> Klinikler { get; set; }
        public DbSet<Hizmet> Hizmetler { get; set; }
        public DbSet<Hekim> Hekimler { get; set; }
        public DbSet<HekimHizmet> HekimHizmetler { get; set; }
        public DbSet<HekimMusaitlik> HekimMusaitlikler { get; set; }
        public DbSet<Hayvan> Hayvanlar { get; set; }
        public DbSet<AsiKaydi> AsiKayitlari { get; set; }
        public DbSet<Randevu> Randevular { get; set; }
        public DbSet<MuayeneNotu> MuayeneNotlari { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Decimal precision
            builder.Entity<Hizmet>()
                .Property(h => h.Ucret)
                .HasColumnType("decimal(10,2)");

            // Randevu → Sahip (restrict delete)
            builder.Entity<Randevu>()
                .HasOne(r => r.Sahip)
                .WithMany()
                .HasForeignKey(r => r.SahipId)
                .OnDelete(DeleteBehavior.Restrict);

            // Hayvan → Sahip
            builder.Entity<Hayvan>()
                .HasOne(h => h.Sahip)
                .WithMany(u => u.Hayvanlar)
                .HasForeignKey(h => h.SahipId)
                .OnDelete(DeleteBehavior.Cascade);

            // Hekim → User (optional)
            builder.Entity<Hekim>()
                .HasOne(h => h.User)
                .WithMany()
                .HasForeignKey(h => h.UserId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            // MuayeneNotu → Randevu (1:1)
            builder.Entity<MuayeneNotu>()
                .HasOne(m => m.Randevu)
                .WithOne(r => r.MuayeneNotu)
                .HasForeignKey<MuayeneNotu>(m => m.RandevuId)
                .OnDelete(DeleteBehavior.Cascade);

            // Randevu → Hekim (restrict)
            builder.Entity<Randevu>()
                .HasOne(r => r.Hekim)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HekimId)
                .OnDelete(DeleteBehavior.Restrict);

            // Randevu → Hizmet (restrict)
            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Randevu → Hayvan (cascade)
            builder.Entity<Randevu>()
                .HasOne(r => r.Hayvan)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            // Hekim ↔ Hizmet (many-to-many)
            builder.Entity<HekimHizmet>()
                .HasKey(hh => new { hh.HekimId, hh.HizmetId });

            builder.Entity<HekimHizmet>()
                .HasOne(hh => hh.Hekim)
                .WithMany(h => h.HekimHizmetler)
                .HasForeignKey(hh => hh.HekimId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<HekimHizmet>()
                .HasOne(hh => hh.Hizmet)
                .WithMany(h => h.HekimHizmetler)
                .HasForeignKey(hh => hh.HizmetId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
