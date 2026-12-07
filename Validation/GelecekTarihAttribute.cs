using System.ComponentModel.DataAnnotations;

namespace VetClinic.Validation;

/// <summary>
/// Randevu veya sonraki aşı tarihlerinin geçmişte olmamasını denetleyen özel attribute.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class GelecekTarihAttribute : ValidationAttribute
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
}
