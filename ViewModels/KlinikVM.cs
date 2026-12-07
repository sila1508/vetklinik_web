using System.ComponentModel.DataAnnotations;
using VetClinic.Validation;

namespace VetClinic.ViewModels;

public class KlinikVM : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalıdır.")]
    [BuyukHarfleBaslar]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(300, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adres")]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; } = new TimeOnly(8, 0);

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; } = new TimeOnly(19, 0);

    [Display(Name = "Aktif Hizmet")]
    public bool Aktif { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (KapanisSaati <= AcilisSaati)
        {
            yield return new ValidationResult(
                "Kapanış saati, açılış saatinden sonra olmalıdır.",
                [nameof(KapanisSaati)]);
        }
    }
}
