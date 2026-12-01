using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        [Required]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Required]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        [Required]
        public DateTime RandevuTarihi { get; set; }

        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }

        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(500)]
        public string? MuayeneNotu { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    }
}
