using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public class HastaTakipService : IHastaTakipService
    {
        private readonly ApplicationDbContext _context;

        public HastaTakipService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<VeterinerDto>> TumVeterinerleriGetirAsync()
        {
            return await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    Telefon = v.Telefon,
                    Hizmetler = v.VeterinerHizmetler
                        .Where(vh => vh.Hizmet != null)
                        .Select(vh => vh.Hizmet!.Ad)
                        .ToList()
                })
                .ToListAsync();
        }

        public async Task<List<AsiKaydiDto>> AsiTakvimiGetirAsync(string kullaniciId, string? hayvanAdi = null, bool isAdmin = false)
        {
            var query = _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .AsQueryable();

            if (!isAdmin)
                query = query.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipId == kullaniciId);

            if (!string.IsNullOrWhiteSpace(hayvanAdi))
            {
                var aranan = hayvanAdi.Trim().ToLower();
                query = query.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.Ad.ToLower().Contains(aranan));
            }

            var kayitlar = await query
                .OrderBy(a => a.SonrakiDozTarihi ?? a.YapildigiTarih)
                .ToListAsync();

            var bugun = DateTime.Today;

            return kayitlar.Select(a =>
            {
                string durum = "Tek Doz / Tamamlandı";
                if (a.SonrakiDozTarihi.HasValue)
                {
                    if (a.SonrakiDozTarihi.Value.Date < bugun)
                        durum = "Gecikmiş";
                    else if (a.SonrakiDozTarihi.Value.Date <= bugun.AddDays(30))
                        durum = "Yaklaşıyor";
                    else
                        durum = "Planlandı";
                }

                return new AsiKaydiDto
                {
                    Id = a.Id,
                    EvcilHayvanId = a.EvcilHayvanId,
                    HayvanAd = a.EvcilHayvan?.Ad ?? "",
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    Durum = durum,
                    Notlar = a.Notlar
                };
            }).ToList();
        }

        public async Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync()
        {
            return await _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                .GroupBy(r => r.Hizmet != null ? r.Hizmet.Ad : "Diğer")
                .Select(g => new HizmetCiroRaporDto
                {
                    HizmetAdi = g.Key,
                    RandevuSayisi = g.Count(),
                    ToplamCiro = g.Sum(r => r.Ucret)
                })
                .OrderByDescending(x => x.ToplamCiro)
                .ToListAsync();
        }
    }
}