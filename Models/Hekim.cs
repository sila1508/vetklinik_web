using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public class Hekim
    {
        public int Id { get; set; }

        public int KlinikId { get; set; }

        // Identity user bağlantısı (opsiyonel - Veteriner rolü)
        public string? UserId { get; set; }

        [Required, MaxLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [MaxLength(200)]
        [Display(Name = "Uzmanlık Alanları")]
        public string? UzmanlikAlanlari { get; set; }

        [MaxLength(20)]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [MaxLength(200)]
        [EmailAddress]
        [Display(Name = "E-posta")]
        public string? Email { get; set; }

        public bool Aktif { get; set; } = true;

        // Navigation
        public Klinik? Klinik { get; set; }
        public ApplicationUser? User { get; set; }
        public ICollection<HekimMusaitlik> Musaitlikler { get; set; } = new List<HekimMusaitlik>();
        public ICollection<HekimHizmet> HekimHizmetler { get; set; } = new List<HekimHizmet>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
