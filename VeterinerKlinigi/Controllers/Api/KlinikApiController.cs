using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("api/klinik")]
    public class KlinikApiController : ControllerBase
    {
        private readonly IHastaTakipService _hastaTakipService;
        private readonly IRandevuService _randevuService;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public KlinikApiController(
            IHastaTakipService hastaTakipService,
            IRandevuService randevuService,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _hastaTakipService = hastaTakipService;
            _randevuService = randevuService;
            _context = context;
            _userManager = userManager;
        }

        // 1) Tüm veteriner hekimleri listeleme
        // GET: /api/klinik/veterinerler
        [HttpGet("veterinerler")]
        public async Task<ActionResult<List<VeterinerDto>>> VeterinerleriGetir([FromQuery] string? uzmanlik = null)
        {
            var liste = await _hastaTakipService.TumVeterinerleriGetirAsync();

            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                var aranan = uzmanlik.Trim().ToLower();
                liste = liste.Where(v => v.UzmanlikAlani.ToLower().Contains(aranan)).ToList();
            }

            return Ok(liste);
        }

        // 2) Belirli bir tarihte, seçilen hizmet için uygun hekim ve saatleri getirme
        // GET: /api/klinik/uygun-saatler?hizmetId=1&tarih=2026-12-14
        [HttpGet("uygun-saatler")]
        public async Task<ActionResult<List<UygunSaatSlotDto>>> UygunSaatleriGetir(
            [FromQuery] int hizmetId,
            [FromQuery] DateTime? tarih)
        {
            if (hizmetId <= 0 || !tarih.HasValue)
                return BadRequest(new { mesaj = "Geçerli bir hizmetId ve tarih (YYYY-AA-GG) parametresi giriniz." });

            bool hizmetVar = await _context.Hizmetler.AnyAsync(h => h.Id == hizmetId);
            if (!hizmetVar)
                return NotFound(new { mesaj = $"ID={hizmetId} olan hizmet bulunamadı." });

            var slotlar = await _randevuService.UygunSaatleriGetirAsync(hizmetId, tarih.Value);
            return Ok(slotlar);
        }

        // 3) Bir evcil hayvanın aşı geçmişini ve yaklaşan aşılarını getirme (Yetkilendirmeli)
        // GET: /api/klinik/asi-takvimi?hayvanAdi=Pamuk
        [HttpGet("asi-takvimi")]
        [Authorize]
        public async Task<ActionResult<List<AsiKaydiDto>>> AsiTakvimiGetir([FromQuery] string? hayvanAdi = null)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            bool isAdmin = User.IsInRole("Admin");

            var kayitlar = await _hastaTakipService.AsiTakvimiGetirAsync(userId, hayvanAdi, isAdmin);
            if (!kayitlar.Any())
                return NotFound(new { mesaj = "Eşleşen aşı kaydı bulunamadı." });

            return Ok(kayitlar);
        }

        // 4) Hizmet türüne göre randevu sayısı ve ciro raporu (Sadece Admin)
        // GET: /api/klinik/ciro-raporu
        [HttpGet("ciro-raporu")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<HizmetCiroRaporDto>>> CiroRaporuGetir()
        {
            var rapor = await _hastaTakipService.HizmetCiroRaporuGetirAsync();
            return Ok(rapor);
        }

        // 5) API üzerinden yeni randevu oluşturma (201 Created / 400 BadRequest)
        // POST: /api/klinik/randevu
        [HttpPost("randevu")]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<ActionResult<RandevuSonucDto>> RandevuOlustur([FromBody] RandevuOlusturDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = _userManager.GetUserId(User) ?? string.Empty;
            var sonuc = await _randevuService.RandevuOlusturAsync(userId, dto);

            if (!sonuc.Basarili)
                return BadRequest(sonuc);

            return StatusCode(StatusCodes.Status201Created, sonuc);
        }
    }
}
