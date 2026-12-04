using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public interface IRandevuService
    {
        Task<List<UygunSaatSlotDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih);
        Task<RandevuSonucDto> RandevuOlusturAsync(string kullaniciId, RandevuOlusturDto dto);
        Task<RandevuSonucDto> RandevuDurumGuncelleAsync(int randevuId, RandevuDurumu yeniDurum, string? muayeneNotu, string islemYapanUserId, bool isAdmin);
    }
}
