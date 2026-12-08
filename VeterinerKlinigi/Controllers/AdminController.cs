using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.HizmetSayisi = await _context.Hizmetler.CountAsync();
            ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync();
            ViewBag.HayvanSayisi = await _context.EvcilHayvanlar.CountAsync();
            ViewBag.BekleyenRandevuSayisi = await _context.Randevular
                .CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
            return View();
        }

        // --- KLİNİK AYARLARI ---
        [HttpGet]
        public async Task<IActionResult> Klinik()
        {
            var klinik = await _context.Klinikler.FirstOrDefaultAsync() ?? new Klinik();
            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Klinik(Klinik model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (model.AcilisSaati >= model.KapanisSaati)
            {
                ModelState.AddModelError("", "Açılış saati kapanış saatinden önce olmalıdır.");
                return View(model);
            }

            if (model.Id == 0)
                _context.Klinikler.Add(model);
            else
                _context.Klinikler.Update(model);

            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Klinik bilgileri güncellendi.";
            return RedirectToAction(nameof(Klinik));
        }

        // --- HİZMETLER CRUD ---
        public async Task<IActionResult> Hizmetler()
        {
            var hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            return View(hizmetler);
        }

        [HttpGet]
        public IActionResult HizmetEkle()
        {
            ViewBag.Islem = "Yeni Hizmet Ekle";
            return View("HizmetForm", new Hizmet());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetEkle(Hizmet model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Islem = "Yeni Hizmet Ekle";
                return View("HizmetForm", model);
            }

            var klinik = await _context.Klinikler.FirstOrDefaultAsync();
            model.KlinikId = klinik?.Id ?? 1;

            _context.Hizmetler.Add(model);
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Hizmet eklendi.";
            return RedirectToAction(nameof(Hizmetler));
        }

        [HttpGet]
        public async Task<IActionResult> HizmetDuzenle(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();

            ViewBag.Islem = "Hizmeti Düzenle";
            return View("HizmetForm", hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetDuzenle(Hizmet model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Islem = "Hizmeti Düzenle";
                return View("HizmetForm", model);
            }

            _context.Hizmetler.Update(model);
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Hizmet güncellendi.";
            return RedirectToAction(nameof(Hizmetler));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetSil(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet != null)
            {
                bool randevusuVar = await _context.Randevular.AnyAsync(r => r.HizmetId == id);
                if (randevusuVar)
                {
                    TempData["Hata"] = "Bu hizmete ait randevular bulunduğu için silinemez.";
                    return RedirectToAction(nameof(Hizmetler));
                }

                _context.Hizmetler.Remove(hizmet);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Hizmet silindi.";
            }
            return RedirectToAction(nameof(Hizmetler));
        }

        // --- VETERİNERLER CRUD ---
        public async Task<IActionResult> Veterinerler()
        {
            var liste = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
            return View(liste);
        }

        [HttpGet]
        public async Task<IActionResult> VeterinerEkle()
        {
            ViewBag.Islem = "Yeni Veteriner Ekle";
            ViewBag.TumHizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            return View("VeterinerForm", new VeterinerFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerEkle(VeterinerFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Sifre))
                ModelState.AddModelError("Sifre", "Yeni veteriner için giriş şifresi zorunludur.");

            if (!ModelState.IsValid)
            {
                ViewBag.Islem = "Yeni Veteriner Ekle";
                ViewBag.TumHizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
                return View("VeterinerForm", model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                AdSoyad = model.AdSoyad,
                EmailConfirmed = true
            };

            var userResult = await _userManager.CreateAsync(user, model.Sifre!);
            if (!userResult.Succeeded)
            {
                foreach (var err in userResult.Errors)
                    ModelState.AddModelError("", err.Description);

                ViewBag.Islem = "Yeni Veteriner Ekle";
                ViewBag.TumHizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
                return View("VeterinerForm", model);
            }

            await _userManager.AddToRoleAsync(user, "Veteriner");

            var veteriner = new Veteriner
            {
                AdSoyad = model.AdSoyad,
                UzmanlikAlani = model.UzmanlikAlani,
                Telefon = model.Telefon,
                Email = model.Email,
                UserId = user.Id
            };

            foreach (var hizmetId in model.SeciliHizmetIds)
                veteriner.VeterinerHizmetler.Add(new VeterinerHizmet { HizmetId = hizmetId });

            _context.Veterinerler.Add(veteriner);
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Veteriner hekim ve giriş hesabı oluşturuldu.";
            return RedirectToAction(nameof(Veterinerler));
        }

        [HttpGet]
        public async Task<IActionResult> VeterinerDuzenle(int id)
        {
            var vet = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null) return NotFound();

            var model = new VeterinerFormViewModel
            {
                Id = vet.Id,
                AdSoyad = vet.AdSoyad,
                UzmanlikAlani = vet.UzmanlikAlani,
                Telefon = vet.Telefon,
                Email = vet.Email ?? "",
                SeciliHizmetIds = vet.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList()
            };

            ViewBag.Islem = "Veteriner Düzenle";
            ViewBag.TumHizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            return View("VeterinerForm", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerDuzenle(VeterinerFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Islem = "Veteriner Düzenle";
                ViewBag.TumHizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
                return View("VeterinerForm", model);
            }

            var vet = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == model.Id);

            if (vet == null) return NotFound();

            vet.AdSoyad = model.AdSoyad;
            vet.UzmanlikAlani = model.UzmanlikAlani;
            vet.Telefon = model.Telefon;
            vet.Email = model.Email;

            vet.VeterinerHizmetler.Clear();
            foreach (var hizmetId in model.SeciliHizmetIds)
                vet.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = vet.Id, HizmetId = hizmetId });

            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Veteriner bilgileri güncellendi.";
            return RedirectToAction(nameof(Veterinerler));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerSil(int id)
        {
            var vet = await _context.Veterinerler.FindAsync(id);
            if (vet != null)
            {
                bool randevusuVar = await _context.Randevular.AnyAsync(r => r.VeterinerId == id);
                if (randevusuVar)
                {
                    TempData["Hata"] = "Bu veterinere ait randevular bulunduğu için silinemez.";
                    return RedirectToAction(nameof(Veterinerler));
                }

                _context.Veterinerler.Remove(vet);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Veteriner silindi.";
            }
            return RedirectToAction(nameof(Veterinerler));
        }

        // --- VETERİNER MÜSAİTLİK SAATLERİ ---
        [HttpGet]
        public async Task<IActionResult> Musaitlikler(int id)
        {
            var vet = await _context.Veterinerler
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null) return NotFound();
            return View(vet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikEkle(int veterinerId, DayOfWeek gun, TimeSpan baslangicSaati, TimeSpan bitisSaati)
        {
            if (baslangicSaati >= bitisSaati)
            {
                TempData["Hata"] = "Başlangıç saati bitiş saatinden önce olmalıdır.";
                return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
            }

            _context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
            {
                VeterinerId = veterinerId,
                Gun = gun,
                BaslangicSaati = baslangicSaati,
                BitisSaati = bitisSaati
            });
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Müsaitlik aralığı eklendi.";
            return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(int id, int veterinerId)
        {
            var kayit = await _context.VeterinerMusaitlikler.FindAsync(id);
            if (kayit != null)
            {
                _context.VeterinerMusaitlikler.Remove(kayit);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Müsaitlik kaydı silindi.";
            }
            return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
        }

        [HttpGet]
        public IActionResult Raporlar()
        {
            return View();
        }

    }
}