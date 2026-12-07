using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels;

public class MuayeneNotuVM : IValidatableObject
{
    [Required]
    public int RandevuId { get; set; }

    public string? HayvanIsim { get; set; }
    public string? HizmetAd { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Teşhis / Ön Tanı")]
    public string? Teshis { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Uygulanan Tedavi")]
    public string? Tedavi { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Reçete / İlaçlar")]
    public string? Ilaclar { get; set; }

    [Display(Name = "Genel Muayene Notları")]
    public string? Not { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Kontrol Randevusu Tarihi")]
    public DateTime? KontrolTarihi { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Teshis) &&
            string.IsNullOrWhiteSpace(Tedavi) &&
            string.IsNullOrWhiteSpace(Not))
        {
            yield return new ValidationResult(
                "Lütfen en azından teşhis, tedavi veya genel muayene notu alanlarından birini doldurun.");
        }
    }
}
