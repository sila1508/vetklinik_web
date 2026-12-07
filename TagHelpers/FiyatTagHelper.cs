using Microsoft.AspNetCore.Razor.TagHelpers;

namespace VetClinic.TagHelpers;

/// <summary>
/// Ücret değerlerini para birimiyle biçimlendiren özel Fiyat Tag Helper'ı.
/// Kullanımı: <fiyat deger="350.0" />
/// </summary>
public class FiyatTagHelper : TagHelper
{
    public decimal Deger { get; set; }
    public string ParaBirimi { get; set; } = "₺";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "fw-bold text-primary");
        output.Content.SetContent($"{Deger:N2} {ParaBirimi}");
    }
}
