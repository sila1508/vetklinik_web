using System.ComponentModel.DataAnnotations;

namespace VetClinic.DTOs
{
    public class HekimDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string? UzmanlikAlanlari { get; set; }
        public string? Email { get; set; }
        public string KlinikAd { get; set; } = string.Empty;
        public bool Aktif { get; set; }
        public List<string> VerebildigiHizmetler { get; set; } = new();
    }

    public class HekimMusaitlikDto
    {
        public int HekimId { get; set; }
        public string HekimAd { get; set; } = string.Empty;
        public string Gun { get; set; } = string.Empty;
        public string BaslangicSaati { get; set; } = string.Empty;
        public string BitisSaati { get; set; } = string.Empty;
        public List<string> MusaitSaatler { get; set; } = new();
    }

    public class RandevuDto
    {
        public int Id { get; set; }
        public string HayvanIsim { get; set; } = string.Empty;
        public string HekimAd { get; set; } = string.Empty;
        public string HizmetAd { get; set; } = string.Empty;
        public DateTime RandevuTarihi { get; set; }
        public string Durum { get; set; } = string.Empty;
        public decimal Ucret { get; set; }
        public string? SahipNotu { get; set; }
    }

    public class RandevuOlusturDto
    {
        [Required(ErrorMessage = "HayvanId zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir HayvanId giriniz.")]
        public int HayvanId { get; set; }

        [Required(ErrorMessage = "HekimId zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir HekimId giriniz.")]
        public int HekimId { get; set; }

        [Required(ErrorMessage = "HizmetId zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir HizmetId giriniz.")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "RandevuTarihi zorunludur.")]
        public DateTime RandevuTarihi { get; set; }

        [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
        public string? SahipNotu { get; set; }
    }

    public class AsiDto
    {
        public int Id { get; set; }
        public string HayvanIsim { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapilanTarih { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public string? UygulayanHekim { get; set; }
        public bool YaklasiYor { get; set; }
    }

    public class HizmetRaporDto
    {
        public int HizmetId { get; set; }
        public string HizmetAd { get; set; } = string.Empty;
        public int RandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }

    public class UygunSaatDto
    {
        public int HekimId { get; set; }
        public string HekimAd { get; set; } = string.Empty;
        public List<string> MusaitSaatler { get; set; } = new();
    }
}
