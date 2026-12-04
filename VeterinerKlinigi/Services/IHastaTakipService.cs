using VeterinerKlinigi.DTOs;

namespace VeterinerKlinigi.Services
{
    public interface IHastaTakipService
    {
        Task<List<VeterinerDto>> TumVeterinerleriGetirAsync();
        Task<List<AsiKaydiDto>> AsiTakvimiGetirAsync(string kullaniciId, string? hayvanAdi = null, bool isAdmin = false);
        Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync();
    }
}
