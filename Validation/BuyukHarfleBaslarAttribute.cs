using System.ComponentModel.DataAnnotations;

namespace VetClinic.Validation;

/// <summary>
/// Metin alanlarının büyük harfle başlamasını denetleyen özel doğrulama attribute'ü.
/// Kullanımı: [BuyukHarfleBaslar]
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class BuyukHarfleBaslarAttribute : ValidationAttribute
{
    public BuyukHarfleBaslarAttribute() : base("{0} büyük harfle başlamalıdır.") { }

    public override bool IsValid(object? value)
    {
        if (value is not string metin || metin.Length == 0)
            return true; // Boş kontrolü [Required]'ın görevidir

        return char.IsUpper(metin[0]);
    }
}
