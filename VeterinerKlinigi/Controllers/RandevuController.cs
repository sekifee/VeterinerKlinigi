using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRandevuService _randevuService;

        public RandevuController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IRandevuService randevuService)
        {
            _context = context;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        private string CurrentUserId => _userManager.GetUserId(User) ?? string.Empty;
        private bool IsAdmin => User.IsInRole("Admin");
        private bool IsVeteriner => User.IsInRole("Veteriner");

        public async Task<IActionResult> Index()
        {
            var query = _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (IsAdmin)
            {
                // Admin tüm randevuları görür
            }
            else if (IsVeteriner)
            {
                query = query.Where(r => r.Veteriner != null && r.Veteriner.UserId == CurrentUserId);
            }
            else
            {
                query = query.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == CurrentUserId);
            }

            var liste = await query
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            return View(liste);
        }

        [HttpGet]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Olustur()
        {
            await DropdownlariDoldurAsync();
            return View(new RandevuOlusturDto
            {
                RandevuTarihi = DateTime.Today.AddDays(1).AddHours(10)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Olustur(RandevuOlusturDto dto)
        {
            if (!ModelState.IsValid)
            {
                await DropdownlariDoldurAsync();
                return View(dto);
            }

            var sonuc = await _randevuService.RandevuOlusturAsync(CurrentUserId, dto);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError("", sonuc.Mesaj);
                await DropdownlariDoldurAsync();
                return View(dto);
            }

            TempData["Mesaj"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> UygunSaatlerJson(int hizmetId, DateTime tarih)
        {
            var slotlar = await _randevuService.UygunSaatleriGetirAsync(hizmetId, tarih);
            return Json(slotlar);
        }

        [HttpGet]
        public async Task<IActionResult> Detay(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            // IDOR koruması
            bool yetkili = IsAdmin
                || (IsVeteriner && randevu.Veteriner?.UserId == CurrentUserId)
                || (randevu.EvcilHayvan?.SahipId == CurrentUserId);

            if (!yetkili) return Forbid();

            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> DurumGuncelle(int id, RandevuDurumu yeniDurum, string? muayeneNotu)
        {
            var sonuc = await _randevuService.RandevuDurumGuncelleAsync(id, yeniDurum, muayeneNotu, CurrentUserId, IsAdmin);
            if (sonuc.Basarili)
                TempData["Mesaj"] = sonuc.Mesaj;
            else
                TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction(nameof(Detay), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            bool sahibiMi = randevu.EvcilHayvan?.SahipId == CurrentUserId;
            if (!IsAdmin && !sahibiMi)
                return Forbid();

            if (!IsAdmin && randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["Hata"] = "Yalnızca 'Bekliyor' durumundaki randevular iptal edilebilir.";
                return RedirectToAction(nameof(Index));
            }

            _context.Randevular.Remove(randevu);
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Randevu silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task DropdownlariDoldurAsync()
        {
            ViewBag.Hayvanlar = await _context.EvcilHayvanlar
                .Where(h => h.SahipId == CurrentUserId)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            ViewBag.Hizmetler = await _context.Hizmetler
                .OrderBy(h => h.Ad)
                .ToListAsync();

            ViewBag.Veterinerler = await _context.Veterinerler
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
        }
    }
}
