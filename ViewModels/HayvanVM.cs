using System.ComponentModel.DataAnnotations;
using VetClinic.Validation;

namespace VetClinic.ViewModels;

public class HayvanVM : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalıdır.")]
    [BuyukHarfleBaslar]
    [Display(Name = "Hayvan İsmi")]
    public string Isim { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} seçilmelidir.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Display(Name = "Doğum Tarihi")]
    public DateTime? DogumTarihi { get; set; }

    [Range(0.05, 200.0, ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Ağırlık (kg)")]
    public double? Kilo { get; set; }

    [StringLength(10, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Cinsiyet")]
    public string? Cinsiyet { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Özel Notlar")]
    public string? Notlar { get; set; }

    public string? FotografYolu { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi.HasValue && DogumTarihi.Value > DateTime.Today)
        {
            yield return new ValidationResult(
                "Doğum tarihi bugünden ileri bir tarih olamaz.",
                [nameof(DogumTarihi)]);
        }
    }
}
