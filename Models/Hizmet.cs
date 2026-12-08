using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public class Hizmet
    {
        public int Id { get; set; }

        public int KlinikId { get; set; }

        [Required, MaxLength(200)]
        [Display(Name = "Hizmet Adı")]
        public string Ad { get; set; } = string.Empty;

        [MaxLength(500)]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        [Display(Name = "Süre (Dakika)")]
        [Range(5, 480)]
        public int SureDakika { get; set; } = 30;

        [Display(Name = "Ücret (₺)")]
        [Range(0, 99999)]
        public decimal Ucret { get; set; }

        public bool Aktif { get; set; } = true;

        // Navigation
        public Klinik? Klinik { get; set; }
        public ICollection<HekimHizmet> HekimHizmetler { get; set; } = new List<HekimHizmet>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
