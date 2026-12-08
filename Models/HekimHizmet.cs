namespace VetClinic.Models
{
    public class HekimHizmet
    {
        public int HekimId { get; set; }
        public Hekim? Hekim { get; set; }

        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }
    }
}
