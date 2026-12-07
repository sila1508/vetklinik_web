using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public class Klinik
    {
        public int Id { get; set; }

        [Required, MaxLength(200)]
        [Display(Name = "Klinik Adı")]
        public string Ad { get; set; } = string.Empty;

        [MaxLength(500)]
        [Display(Name = "Adres")]
        public string? Adres { get; set; }

        [MaxLength(20)]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [Display(Name = "Açılış Saati")]
        public TimeOnly AcilisSaati { get; set; } = new TimeOnly(8, 0);

        [Display(Name = "Kapanış Saati")]
        public TimeOnly KapanisSaati { get; set; } = new TimeOnly(18, 0);

        public bool Aktif { get; set; } = true;

        // Navigation
        public ICollection<Hekim> Hekimler { get; set; } = new List<Hekim>();
        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    }
}
