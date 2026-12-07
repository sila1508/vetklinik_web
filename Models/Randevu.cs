using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public enum RandevuDurumu
    {
        Bekliyor = 0,
        Onaylandi = 1,
        Reddedildi = 2,
        Tamamlandi = 3,
        IptalEdildi = 4
    }

    public class Randevu
    {
        public int Id { get; set; }

        public int HayvanId { get; set; }
        public int HekimId { get; set; }
        public int HizmetId { get; set; }

        [Required]
        public string SahipId { get; set; } = string.Empty;

        [Display(Name = "Randevu Tarihi/Saati")]
        public DateTime RandevuTarihi { get; set; }

        [Display(Name = "Durum")]
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [MaxLength(500)]
        [Display(Name = "Sahip Notu")]
        public string? SahipNotu { get; set; }

        [MaxLength(500)]
        [Display(Name = "Red Nedeni")]
        public string? RedNedeni { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        // Navigation
        public Hayvan? Hayvan { get; set; }
        public Hekim? Hekim { get; set; }
        public Hizmet? Hizmet { get; set; }
        public ApplicationUser? Sahip { get; set; }
        public MuayeneNotu? MuayeneNotu { get; set; }
    }
}
