using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public class HekimMusaitlik
    {
        public int Id { get; set; }

        public int HekimId { get; set; }

        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [Display(Name = "Başlangıç")]
        public TimeOnly BaslangicSaati { get; set; }

        [Display(Name = "Bitiş")]
        public TimeOnly BitisSaati { get; set; }

        // Navigation
        public Hekim? Hekim { get; set; }
    }
}
