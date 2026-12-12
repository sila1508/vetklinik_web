using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        public int HayvanId { get; set; }

        [Required, MaxLength(200)]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Display(Name = "Aşının Yapıldığı Tarih")]
        [DataType(DataType.Date)]
        public DateTime YapilanTarih { get; set; }

        [Display(Name = "Sonraki Doz Tarihi")]
        [DataType(DataType.Date)]
        public DateTime? SonrakiDozTarihi { get; set; }

        [MaxLength(200)]
        [Display(Name = "Uygulayan Hekim")]
        public string? UygulayanHekim { get; set; }

        [MaxLength(500)]
        [Display(Name = "Notlar")]
        public string? Notlar { get; set; }

        // Navigation
        public Hayvan? Hayvan { get; set; }
    }
}
