using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public class MuayeneNotu
    {
        public int Id { get; set; }

        public int RandevuId { get; set; }

        [Required]
        [Display(Name = "Muayene Notu")]
        public string Not { get; set; } = string.Empty;

        [MaxLength(500)]
        [Display(Name = "Teşhis")]
        public string? Teshis { get; set; }

        [MaxLength(500)]
        [Display(Name = "Tedavi")]
        public string? Tedavi { get; set; }

        [MaxLength(500)]
        [Display(Name = "İlaçlar")]
        public string? Ilaclar { get; set; }

        [Display(Name = "Kontrol Tarihi")]
        [DataType(DataType.Date)]
        public DateTime? KontrolTarihi { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        // Navigation
        public Randevu? Randevu { get; set; }
    }
}
