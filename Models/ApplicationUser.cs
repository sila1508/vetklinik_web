using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required, MaxLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Adres { get; set; }

        [MaxLength(100)]
        public string? McpApiToken { get; set; }

        public DateTime KayitTarihi { get; set; } = DateTime.Now;

        // Navigation
        public ICollection<Hayvan> Hayvanlar { get; set; } = new List<Hayvan>();
    }
}
