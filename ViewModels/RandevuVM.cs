using System.ComponentModel.DataAnnotations;
using VetClinic.Validation;

namespace VetClinic.ViewModels;

public class RandevuOlusturVM : IValidatableObject
{
    [Required(ErrorMessage = "{0} seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int? HayvanId { get; set; }

    [Required(ErrorMessage = "{0} seçimi zorunludur.")]
    [Display(Name = "Hekim")]
    public int? HekimId { get; set; }

    [Required(ErrorMessage = "{0} seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [GelecekTarih]
    [Display(Name = "Randevu Tarihi ve Saati")]
    public DateTime? RandevuTarihi { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Şikayet / Sahip Notu")]
    public string? SahipNotu { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (RandevuTarihi.HasValue && RandevuTarihi.Value < DateTime.Now)
        {
            yield return new ValidationResult(
                "Randevu tarihi geçmiş bir zaman olamaz.",
                [nameof(RandevuTarihi)]);
        }
    }
}
