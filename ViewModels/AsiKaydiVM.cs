using System.ComponentModel.DataAnnotations;
using VetClinic.Validation;

namespace VetClinic.ViewModels;

public class AsiKaydiVM : IValidatableObject
{
    public int Id { get; set; }

    [Required]
    public int HayvanId { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalıdır.")]
    [BuyukHarfleBaslar]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Display(Name = "Uygulanma Tarihi")]
    public DateTime? YapilanTarih { get; set; } = DateTime.Today;

    [Display(Name = "Sonraki Doz Tarihi")]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(150, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Uygulayan Hekim")]
    public string? UygulayanHekim { get; set; }

    [StringLength(300, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Notları")]
    public string? Notlar { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SonrakiDozTarihi.HasValue && YapilanTarih.HasValue && SonrakiDozTarihi.Value <= YapilanTarih.Value)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi, aşının yapıldığı tarihten sonraki bir gün olmalıdır.",
                [nameof(SonrakiDozTarihi)]);
        }
    }
}
