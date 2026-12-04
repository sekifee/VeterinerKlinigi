using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public class RandevuService : IRandevuService
    {
        private readonly ApplicationDbContext _context;

        public RandevuService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<UygunSaatSlotDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
        {
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return new List<UygunSaatSlotDto>();

            var klinik = await _context.Klinikler.FirstOrDefaultAsync();
            var acilis = klinik?.AcilisSaati ?? new TimeSpan(9, 0, 0);
            var kapanis = klinik?.KapanisSaati ?? new TimeSpan(18, 0, 0);

            var gun = tarih.DayOfWeek;
            var tarihBaslangic = tarih.Date;
            var tarihBitis = tarihBaslangic.AddDays(1);

            var uygunVeterinerler = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .Include(v => v.Musaitlikler)
                .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId)
                         && v.Musaitlikler.Any(m => m.Gun == gun))
                .ToListAsync();

            var gunlukRandevular = await _context.Randevular
                .Where(r => r.RandevuTarihi >= tarihBaslangic
                         && r.RandevuTarihi < tarihBitis
                         && r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            var slotlar = new List<UygunSaatSlotDto>();

            foreach (var vet in uygunVeterinerler)
            {
                var vetRandevulari = gunlukRandevular
                    .Where(r => r.VeterinerId == vet.Id)
                    .ToList();

                foreach (var musaitlik in vet.Musaitlikler.Where(m => m.Gun == gun))
                {
                    var baslangicSaat = musaitlik.BaslangicSaati > acilis ? musaitlik.BaslangicSaati : acilis;
                    var bitisSaat = musaitlik.BitisSaati < kapanis ? musaitlik.BitisSaati : kapanis;

                    var mevcut = tarihBaslangic.Add(baslangicSaat);
                    var sinir = tarihBaslangic.Add(bitisSaat);

                    while (mevcut.AddMinutes(hizmet.SureDakika) <= sinir)
                    {
                        var slotBitis = mevcut.AddMinutes(hizmet.SureDakika);

                        bool gecmis = mevcut <= DateTime.Now;
                        bool cakisiyor = vetRandevulari.Any(r =>
                        {
                            var rBas = r.RandevuTarihi;
                            var rBit = r.RandevuTarihi.AddMinutes(r.SureDakika);
                            return rBas < slotBitis && mevcut < rBit;
                        });

                        if (!gecmis && !cakisiyor)
                        {
                            slotlar.Add(new UygunSaatSlotDto
                            {
                                VeterinerId = vet.Id,
                                VeterinerAd = vet.AdSoyad,
                                Baslangic = mevcut,
                                Bitis = slotBitis
                            });
                        }

                        mevcut = mevcut.AddMinutes(30);
                    }
                }
            }

            return slotlar.OrderBy(s => s.Baslangic).ThenBy(s => s.VeterinerAd).ToList();
        }

        public async Task<RandevuSonucDto> RandevuOlusturAsync(string kullaniciId, RandevuOlusturDto dto)
        {
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == dto.EvcilHayvanId && h.SahipId == kullaniciId);

            if (hayvan == null)
                return new RandevuSonucDto { Basarili = false, Mesaj = "Evcil hayvan bulunamadı veya size ait değil." };

            var hizmet = await _context.Hizmetler.FindAsync(dto.HizmetId);
            if (hizmet == null)
                return new RandevuSonucDto { Basarili = false, Mesaj = "Seçilen hizmet bulunamadı." };

            var veteriner = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == dto.VeterinerId);

            if (veteriner == null)
                return new RandevuSonucDto { Basarili = false, Mesaj = "Seçilen veteriner bulunamadı." };

            if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == dto.HizmetId))
                return new RandevuSonucDto { Basarili = false, Mesaj = $"{veteriner.AdSoyad} seçilen '{hizmet.Ad}' hizmetini vermemektedir." };

            if (dto.RandevuTarihi <= DateTime.Now)
                return new RandevuSonucDto { Basarili = false, Mesaj = "Geçmiş bir tarih veya saate randevu alınamaz." };

            var baslangicSaat = dto.RandevuTarihi.TimeOfDay;
            var bitisSaat = dto.RandevuTarihi.AddMinutes(hizmet.SureDakika).TimeOfDay;

            var klinik = await _context.Klinikler.FirstOrDefaultAsync();
            if (klinik != null && (baslangicSaat < klinik.AcilisSaati || bitisSaat > klinik.KapanisSaati))
                return new RandevuSonucDto { Basarili = false, Mesaj = $"Klinik çalışma saatleri ({klinik.AcilisSaati:hh\\:mm} - {klinik.KapanisSaati:hh\\:mm}) dışındasınız." };

            bool musait = veteriner.Musaitlikler.Any(m =>
                m.Gun == dto.RandevuTarihi.DayOfWeek &&
                baslangicSaat >= m.BaslangicSaati &&
                bitisSaat <= m.BitisSaati);

            if (!musait)
                return new RandevuSonucDto { Basarili = false, Mesaj = $"{veteriner.AdSoyad} seçilen gün ve saat aralığında müsait değildir." };

            var yeniBaslangic = dto.RandevuTarihi;
            var yeniBitis = dto.RandevuTarihi.AddMinutes(hizmet.SureDakika);

            var cakisanRandevu = await _context.Randevular
                .Where(r => r.VeterinerId == dto.VeterinerId
                         && r.RandevuTarihi.Date == yeniBaslangic.Date
                         && r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            var cakisma = cakisanRandevu.FirstOrDefault(r =>
            {
                var rBas = r.RandevuTarihi;
                var rBit = r.RandevuTarihi.AddMinutes(r.SureDakika);
                return rBas < yeniBitis && yeniBaslangic < rBit;
            });

            if (cakisma != null)
            {
                var cakisanBitis = cakisma.RandevuTarihi.AddMinutes(cakisma.SureDakika);
                return new RandevuSonucDto
                {
                    Basarili = false,
                    Mesaj = $"Seçilen saat aralığı veterinerin {cakisma.RandevuTarihi:HH:mm} - {cakisanBitis:HH:mm} randevusu ile çakışıyor."
                };
            }

            var randevu = new Randevu
            {
                EvcilHayvanId = dto.EvcilHayvanId,
                VeterinerId = dto.VeterinerId,
                HizmetId = dto.HizmetId,
                RandevuTarihi = dto.RandevuTarihi,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                OlusturmaTarihi = DateTime.Now
            };

            _context.Randevular.Add(randevu);
            await _context.SaveChangesAsync();

            return new RandevuSonucDto
            {
                Basarili = true,
                Mesaj = "Randevu 'Bekliyor' durumunda başarıyla oluşturuldu.",
                RandevuId = randevu.Id
            };
        }

        public async Task<RandevuSonucDto> RandevuDurumGuncelleAsync(int randevuId, RandevuDurumu yeniDurum, string? muayeneNotu, string islemYapanUserId, bool isAdmin)
        {
            var randevu = await _context.Randevular
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu == null)
                return new RandevuSonucDto { Basarili = false, Mesaj = "Randevu bulunamadı." };

            if (!isAdmin && randevu.Veteriner?.UserId != islemYapanUserId)
                return new RandevuSonucDto { Basarili = false, Mesaj = "Bu randevu üzerinde işlem yapma yetkiniz yok." };

            randevu.Durum = yeniDurum;
            if (!string.IsNullOrWhiteSpace(muayeneNotu))
                randevu.MuayeneNotu = muayeneNotu;

            await _context.SaveChangesAsync();
            return new RandevuSonucDto { Basarili = true, Mesaj = "Randevu güncellendi.", RandevuId = randevu.Id };
        }
    }
}
