using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.McpTools
{
    [McpServerToolType]
    public class KlinikMcpTools
    {
        private readonly IRandevuService _randevuService;
        private readonly IHastaTakipService _hastaTakipService;
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true
        };

        public KlinikMcpTools(
            IRandevuService randevuService,
            IHastaTakipService hastaTakipService,
            ApplicationDbContext context,
            IHttpContextAccessor httpContextAccessor)
        {
            _randevuService = randevuService;
            _hastaTakipService = hastaTakipService;
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        private string CurrentUserId =>
            _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        private bool IsAdmin =>
            _httpContextAccessor.HttpContext?.User.IsInRole("Admin") ?? false;

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirtilen hizmet ID ve tarih (YYYY-AA-GG) icin musait olan veteriner hekim ve bos saat araliklarini listeler.")]
        public async Task<string> UygunSaatlerAsync(
            [Description("Hizmetin veritabani ID degeri (orn. 1)")] int hizmetId,
            [Description("Sorgulanacak tarih, YYYY-AA-GG formatinda (orn. 2026-12-14)")] string tarih)
        {
            if (!DateTime.TryParse(tarih, out var parsedTarih))
                return JsonSerializer.Serialize(new { hata = "Gecersiz tarih formati. Ornek: 2026-12-14" }, _jsonOptions);

            var slotlar = await _randevuService.UygunSaatleriGetirAsync(hizmetId, parsedTarih);
            return JsonSerializer.Serialize(slotlar, _jsonOptions);
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Giris yapan kullanicinin evcil hayvanina ait gecmis ve yaklasan asi kayitlarini doner.")]
        public async Task<string> AsiTakvimiAsync(
            [Description("Evcil hayvanin adi (orn. Pamuk). Bos birakilirsa kullanicinin tum hayvanlarinin asilari doner.")] string? hayvanAdi = null)
        {
            if (string.IsNullOrEmpty(CurrentUserId))
                return JsonSerializer.Serialize(new { hata = "Yetkisiz erisim." }, _jsonOptions);

            var asilar = await _hastaTakipService.AsiTakvimiGetirAsync(CurrentUserId, hayvanAdi, IsAdmin);
            if (!asilar.Any())
                return JsonSerializer.Serialize(new { mesaj = "Eslesen asi kaydi bulunamadi." }, _jsonOptions);

            return JsonSerializer.Serialize(asilar, _jsonOptions);
        }

        [McpServerTool(Name = "hayvanlarim")]
        [Description("Giris yapan kullanicinin sisteme kayitli evcil hayvanlarini ID ve temel bilgileriyle listeler.")]
        public async Task<string> HayvanlarimAsync()
        {
            if (string.IsNullOrEmpty(CurrentUserId))
                return JsonSerializer.Serialize(new { hata = "Yetkisiz erisim." }, _jsonOptions);

            var query = _context.EvcilHayvanlar.AsQueryable();
            if (!IsAdmin)
                query = query.Where(h => h.SahipId == CurrentUserId);

            var liste = await query
                .Select(h => new { h.Id, h.Ad, h.Tur, h.Irk, h.Kilo })
                .ToListAsync();

            return JsonSerializer.Serialize(liste, _jsonOptions);
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Giris yapan kullanicinin evcil hayvani icin 'Bekliyor' durumunda yeni randevu olusturur; cakisma veya musaitlik sorunu varsa nedenini aciklar.")]
        public async Task<string> RandevuOlusturAsync(
            [Description("Evcil hayvanin ID degeri")] int evcilHayvanId,
            [Description("Veteriner hekimin ID degeri")] int veterinerId,
            [Description("Hizmetin ID degeri")] int hizmetId,
            [Description("Randevu tarih ve saati, YYYY-AA-GG HH:mm formatinda (orn. 2026-12-14 14:00)")] string randevuTarihi)
        {
            if (string.IsNullOrEmpty(CurrentUserId))
                return JsonSerializer.Serialize(new { basarili = false, mesaj = "Yetkisiz erisim." }, _jsonOptions);

            if (!DateTime.TryParse(randevuTarihi, out var parsedTarih))
                return JsonSerializer.Serialize(new { basarili = false, mesaj = "Gecersiz tarih formati. Ornek: 2026-12-14 14:00" }, _jsonOptions);

            var sonuc = await _randevuService.RandevuOlusturAsync(CurrentUserId, new RandevuOlusturDto
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                RandevuTarihi = parsedTarih
            });

            return JsonSerializer.Serialize(sonuc, _jsonOptions);
        }
    }
}
