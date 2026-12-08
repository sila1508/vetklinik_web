using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetClinic.Validation;

/// <summary>
/// Metin alanlarının büyük harfle başlamasını denetleyen özel doğrulama attribute'ü (Sunucu + İstemci).
/// Kullanımı: [BuyukHarfleBaslar]
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class BuyukHarfleBaslarAttribute : ValidationAttribute, IClientModelValidator
{
    public BuyukHarfleBaslarAttribute() : base("{0} büyük harfle başlamalıdır.") { }

    public override bool IsValid(object? value)
    {
        if (value is not string metin || metin.Length == 0)
            return true; // Boş kontrolü [Required]'ın görevidir

        return char.IsUpper(metin[0]);
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-buyukharf", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
    }
}
