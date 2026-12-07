using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public class Hayvan
    {
        public int Id { get; set; }

        [Required]
        public string SahipId { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        [Display(Name = "İsim")]
        public string Isim { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = string.Empty;  // kedi, köpek, kuş, vb.

        [MaxLength(100)]
        [Display(Name = "Irk")]
        public string? Irk { get; set; }

        [Display(Name = "Doğum Tarihi")]
        [DataType(DataType.Date)]
        public DateTime? DogumTarihi { get; set; }

        [Display(Name = "Kilo (kg)")]
        [Range(0.1, 500)]
        public double? Kilo { get; set; }

        [Display(Name = "Cinsiyet")]
        public string? Cinsiyet { get; set; }  // Erkek / Dişi

        [MaxLength(300)]
        [Display(Name = "Fotoğraf")]
        public string? FotografYolu { get; set; }

        [MaxLength(500)]
        [Display(Name = "Notlar")]
        public string? Notlar { get; set; }

        public DateTime KayitTarihi { get; set; } = DateTime.Now;

        // Navigation
        public ApplicationUser? Sahip { get; set; }
        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
