using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Uye,Admin")]
    public class EvcilHayvanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public EvcilHayvanController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        private string CurrentUserId => _userManager.GetUserId(User) ?? string.Empty;
        private bool IsAdmin => User.IsInRole("Admin");

        // --- EVCİL HAYVAN CRUD ---
        public async Task<IActionResult> Index()
        {
            var query = _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .AsQueryable();

            if (!IsAdmin)
                query = query.Where(h => h.SahipId == CurrentUserId);

            var liste = await query.OrderBy(h => h.Ad).ToListAsync();
            return View(liste);
        }

        [HttpGet]
        public IActionResult Ekle()
        {
            ViewBag.Islem = "Yeni Evcil Hayvan Ekle";
            return View("Form", new EvcilHayvan { DogumTarihi = DateTime.Today.AddYears(-1) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(EvcilHayvan model, IFormFile? fotograf)
        {
            ModelState.Remove("SahipId");

            if (!ModelState.IsValid)
            {
                ViewBag.Islem = "Yeni Evcil Hayvan Ekle";
                return View("Form", model);
            }

            model.SahipId = CurrentUserId;

            if (fotograf != null && fotograf.Length > 0)
            {
                var yol = await FotografKaydetAsync(fotograf);
                if (yol == null)
                {
                    ModelState.AddModelError("", "Yalnızca .jpg, .jpeg, .png veya .webp dosyaları yüklenebilir.");
                    ViewBag.Islem = "Yeni Evcil Hayvan Ekle";
                    return View("Form", model);
                }
                model.FotografYolu = yol;
            }

            _context.EvcilHayvanlar.Add(model);
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = $"{model.Ad} başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            // IDOR koruması
            if (!IsAdmin && hayvan.SahipId != CurrentUserId)
                return Forbid();

            ViewBag.Islem = "Evcil Hayvanı Düzenle";
            return View("Form", hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(EvcilHayvan model, IFormFile? fotograf)
        {
            ModelState.Remove("SahipId");

            var mevcut = await _context.EvcilHayvanlar.FindAsync(model.Id);
            if (mevcut == null) return NotFound();

            // IDOR koruması
            if (!IsAdmin && mevcut.SahipId != CurrentUserId)
                return Forbid();

            if (!ModelState.IsValid)
            {
                ViewBag.Islem = "Evcil Hayvanı Düzenle";
                return View("Form", model);
            }

            mevcut.Ad = model.Ad;
            mevcut.Tur = model.Tur;
            mevcut.Irk = model.Irk;
            mevcut.DogumTarihi = model.DogumTarihi;
            mevcut.Kilo = model.Kilo;

            if (fotograf != null && fotograf.Length > 0)
            {
                var yol = await FotografKaydetAsync(fotograf);
                if (yol == null)
                {
                    ModelState.AddModelError("", "Yalnızca .jpg, .jpeg, .png veya .webp dosyaları yüklenebilir.");
                    ViewBag.Islem = "Evcil Hayvanı Düzenle";
                    return View("Form", model);
                }
                mevcut.FotografYolu = yol;
            }

            await _context.SaveChangesAsync();
            TempData["Mesaj"] = $"{mevcut.Ad} güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            // IDOR koruması
            if (!IsAdmin && hayvan.SahipId != CurrentUserId)
                return Forbid();

            bool randevusuVar = await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == id);
            if (randevusuVar)
            {
                TempData["Hata"] = "Bu hayvana ait randevu kayıtları bulunduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Evcil hayvan kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        // --- AŞI KAYITLARI CRUD ---
        [HttpGet]
        public async Task<IActionResult> Asilar(int id)
        {
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null) return NotFound();

            // IDOR koruması
            if (!IsAdmin && hayvan.SahipId != CurrentUserId)
                return Forbid();

            return View(hayvan);
        }

        [HttpGet]
        public async Task<IActionResult> AsiEkle(int hayvanId)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(hayvanId);
            if (hayvan == null) return NotFound();

            if (!IsAdmin && hayvan.SahipId != CurrentUserId)
                return Forbid();

            ViewBag.HayvanAd = hayvan.Ad;
            ViewBag.Islem = "Yeni Aşı Kaydı Ekle";
            return View("AsiForm", new AsiKaydi
            {
                EvcilHayvanId = hayvanId,
                YapildigiTarih = DateTime.Today
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiEkle(AsiKaydi model)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(model.EvcilHayvanId);
            if (hayvan == null) return NotFound();

            if (!IsAdmin && hayvan.SahipId != CurrentUserId)
                return Forbid();

            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAd = hayvan.Ad;
                ViewBag.Islem = "Yeni Aşı Kaydı Ekle";
                return View("AsiForm", model);
            }

            _context.AsiKayitlari.Add(model);
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı eklendi.";
            return RedirectToAction(nameof(Asilar), new { id = model.EvcilHayvanId });
        }

        [HttpGet]
        public async Task<IActionResult> AsiDuzenle(int id)
        {
            var asi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null) return NotFound();

            if (!IsAdmin && asi.EvcilHayvan?.SahipId != CurrentUserId)
                return Forbid();

            ViewBag.HayvanAd = asi.EvcilHayvan?.Ad;
            ViewBag.Islem = "Aşı Kaydını Düzenle";
            return View("AsiForm", asi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiDuzenle(AsiKaydi model)
        {
            var mevcut = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == model.Id);

            if (mevcut == null) return NotFound();

            if (!IsAdmin && mevcut.EvcilHayvan?.SahipId != CurrentUserId)
                return Forbid();

            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAd = mevcut.EvcilHayvan?.Ad;
                ViewBag.Islem = "Aşı Kaydını Düzenle";
                return View("AsiForm", model);
            }

            mevcut.AsiAdi = model.AsiAdi;
            mevcut.YapildigiTarih = model.YapildigiTarih;
            mevcut.SonrakiDozTarihi = model.SonrakiDozTarihi;
            mevcut.Notlar = model.Notlar;

            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Asilar), new { id = mevcut.EvcilHayvanId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiSil(int id)
        {
            var asi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null) return NotFound();

            if (!IsAdmin && asi.EvcilHayvan?.SahipId != CurrentUserId)
                return Forbid();

            int hayvanId = asi.EvcilHayvanId;
            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Asilar), new { id = hayvanId });
        }

        private async Task<string?> FotografKaydetAsync(IFormFile dosya)
        {
            var izinli = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!izinli.Contains(uzanti))
                return null;

            var klasor = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(klasor);

            var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
            var tamYol = Path.Combine(klasor, dosyaAdi);

            using var stream = new FileStream(tamYol, FileMode.Create);
            await dosya.CopyToAsync(stream);

            return $"/uploads/{dosyaAdi}";
        }
    }
}
