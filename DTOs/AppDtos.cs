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
    }

    public class HekimMusaitlikDto
    {
        public int HekimId { get; set; }
        public string HekimAd { get; set; } = string.Empty;
        public string Gun { get; set; } = string.Empty;
        public string BaslangicSaati { get; set; } = string.Empty;
        public string BitisSaati { get; set; } = string.Empty;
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
        public int HayvanId { get; set; }
        public int HekimId { get; set; }
        public int HizmetId { get; set; }
        public DateTime RandevuTarihi { get; set; }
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
        public bool YaklasiYor { get; set; }  // 30 gün içinde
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
