using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetClinic.Validation;

/// <summary>
/// Randevu veya sonraki aşı tarihlerinin geçmişte olmamasını denetleyen özel attribute (Sunucu + İstemci).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class GelecekTarihAttribute : ValidationAttribute, IClientModelValidator
{
    public GelecekTarihAttribute() : base("{0} bugünden önceki bir tarih olamaz.") { }

    public override bool IsValid(object? value)
    {
        if (value is null) return true; // [Required] null kontrolünü yapar

        if (value is DateTime tarih)
        {
            return tarih >= DateTime.Today;
        }

        return false;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-gelecektarih", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
    }
}
