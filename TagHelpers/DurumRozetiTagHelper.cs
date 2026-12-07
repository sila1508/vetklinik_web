using Microsoft.AspNetCore.Razor.TagHelpers;
using VetClinic.Models;

namespace VetClinic.TagHelpers;

/// <summary>
/// Randevu durumlarını Bootstrap rozetine çeviren özel Tag Helper.
/// Kullanımı: <durum-rozeti durum="@Model.Durum" />
/// </summary>
public class DurumRozetiTagHelper : TagHelper
{
    public RandevuDurumu Durum { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;

        string badgeClass = Durum switch
        {
            RandevuDurumu.Bekliyor => "badge bg-warning text-dark",
            RandevuDurumu.Onaylandi => "badge bg-success",
            RandevuDurumu.Reddedildi => "badge bg-danger",
            RandevuDurumu.Tamamlandi => "badge bg-primary",
            RandevuDurumu.IptalEdildi => "badge bg-secondary",
            _ => "badge bg-light text-dark"
        };

        output.Attributes.SetAttribute("class", badgeClass);
        output.Content.SetContent(Durum.ToString());
    }
}
