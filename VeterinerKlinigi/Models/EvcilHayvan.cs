using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvan adı zorunludur.")]
        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur (ör. Kedi, Köpek).")]
        [StringLength(50)]
        public string Tur { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Irk { get; set; }

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        public DateTime DogumTarihi { get; set; }

        [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
        public double Kilo { get; set; }

        public string? FotografYolu { get; set; }

        // Hayvan sahibinin Identity UserId'si
        public string SahipId { get; set; } = string.Empty;

        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
