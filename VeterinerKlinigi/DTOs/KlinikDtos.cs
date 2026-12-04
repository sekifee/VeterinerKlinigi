using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.DTOs
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public List<string> Hizmetler { get; set; } = new();
    }

    public class UygunSaatSlotDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAd { get; set; } = string.Empty;
        public DateTime Baslangic { get; set; }
        public DateTime Bitis { get; set; }
        public string SaatAraligi => $"{Baslangic:HH:mm} - {Bitis:HH:mm}";
    }

    public class AsiKaydiDto
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string HayvanAd { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public string Durum { get; set; } = string.Empty;
        public string? Notlar { get; set; }
    }

    public class RandevuOlusturDto
    {
        public int EvcilHayvanId { get; set; }
        public int VeterinerId { get; set; }
        public int HizmetId { get; set; }
        public DateTime RandevuTarihi { get; set; }
    }

    public class RandevuSonucDto
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public int? RandevuId { get; set; }
    }

    public class RandevuDetayDto
    {
        public int Id { get; set; }
        public string HayvanAd { get; set; } = string.Empty;
        public string VeterinerAd { get; set; } = string.Empty;
        public string HizmetAd { get; set; } = string.Empty;
        public DateTime RandevuTarihi { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public RandevuDurumu Durum { get; set; }
        public string? MuayeneNotu { get; set; }
    }

    public class HizmetCiroRaporDto
    {
        public string HizmetAdi { get; set; } = string.Empty;
        public int RandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }
}