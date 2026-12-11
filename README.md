# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241210567
- **Ad Soyad:** Şekife Nur ÇAKMAKÇI
- **Ders Grubu:** 1-B Grubu
- **GitHub Deposu:** https://github.com/sekifee/VeterinerKlinigi

---

## 1. Proje Hakkında

Bu proje, **ASP.NET Core MVC (.NET 10 LTS)**, **Entity Framework Core (SQLite)** ve **MCP (Model Context Protocol)** kullanılarak geliştirilmiş bir Veteriner Kliniği Randevu ve Hasta Takip Sistemidir.

Sistemde üç rol bulunmaktadır:
- **Admin (`b241210567@sakarya.edu.tr`):** Klinik çalışma saatlerini, hizmetleri, veteriner hekimleri, müsaitlik aralıklarını, tüm randevuları ve REST API tabanlı ciro raporlarını yönetir.
- **Veteriner:** Yalnızca kendine gelen randevuları görüntüler, onaylar/reddeder ve tamamlanan randevular için muayene notu girer.
- **Üye (Hayvan Sahibi):** Sisteme kayıt olur, kendi evcil hayvanlarını ve aşı kayıtlarını yönetir, hekim müsaitliği ve hizmet süresi çakışma kontrolüyle randevu alır.

### Kullanılan Teknolojiler
- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#, Entity Framework Core (Code First, Migration), LINQ
- **Veritabanı:** SQLite
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Rol tabanlı + IDOR koruması) ve MCP için HTTP Basic Auth
- **Yapay Zekâ / MCP:** `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- **Frontend:** Bootstrap 5, HTML5, CSS3 (özel pembe-leopar tema), JavaScript, jQuery

### Mimari Yapı
MVC Controller'lar, REST API uçları ve MCP araçlarının tamamı aynı ortak servis katmanını (`IRandevuService`, `IHastaTakipService`) kullanır. Randevu çakışma hesabı (hizmet süresi dahil), klinik çalışma saati ve hekim müsaitlik kontrolleri tek merkezde uygulanır.

---

## 2. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahip olur"
    ApplicationUser ||--o| Veteriner : "hesap baglantisi"
    Klinik ||--o{ Hizmet : "sunar"
    Veteriner ||--o{ VeterinerHizmet : "verebilir"
    Hizmet ||--o{ VeterinerHizmet : "atanir"
    Veteriner ||--o{ VeterinerMusaitlik : "calisma saatleri"
    EvcilHayvan ||--o{ AsiKaydi : "asi gecmisi"
    EvcilHayvan ||--o{ Randevu : "randevu alir"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "kapsar"

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        TimeSpan AcilisSaati
        TimeSpan KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string Email
        string UserId FK
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeSpan BaslangicSaati
        TimeSpan BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        DateTime DogumTarihi
        double Kilo
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateTime YapildigiTarih
        DateTime SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime RandevuTarihi
        int SureDakika
        decimal Ucret
        RandevuDurumu Durum
        string MuayeneNotu
    }
```

---

## 3. Uygulama Ekran Görüntüleri

### Ana Sayfa
[docs/screenshots/anasayfa.png]

### Admin Yönetim Paneli
[docs/screenshots/admin-paneli.png]

### Evcil Hayvanlarım ve Aşı Takibi
[docs/screenshots/evcil-hayvanlar.png]

### Randevu Yönetimi ve Muayene Notu
[docs/screenshots/randevular.png]

### Klinik Raporları (REST API)
[docs/screenshots/raporlar-api.png]

---

## 4. REST API Uçları ve Örnek İstek / Cevaplar

Tüm API uçları doğrudan veritabanı entity'leri yerine DTO döndürür ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`) kullanır.

| Metot | Uç Nokta | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/klinik/veterinerler?uzmanlik=` | Herkese açık | Veteriner hekimleri ve verdikleri hizmetleri listeler (LINQ filtreli) |
| `GET` | `/api/klinik/uygun-saatler?hizmetId=1&tarih=2026-12-14` | Herkese açık | Seçilen tarih ve hizmet için çakışmasız boş saat aralıklarını döner |
| `GET` | `/api/klinik/asi-takvimi?hayvanAdi=Pamuk` | Giriş gerekli | Giriş yapan üyenin hayvanına ait geçmiş/yaklaşan aşıları döner |
| `GET` | `/api/klinik/ciro-raporu` | Sadece Admin | Hizmet türüne göre onaylı/tamamlanan randevu sayısı ve ciro raporu (LINQ `GroupBy`) |
| `POST` | `/api/klinik/randevu` | Üye / Admin | Yeni randevu oluşturur (`201 Created` veya çakışma halinde `400 Bad Request`) |

### Örnek İstek ve Cevap (`GET /api/klinik/veterinerler`)
```json
[
  {
    "id": 1,
    "adSoyad": "Dr. Ayşe Yılmaz",
    "uzmanlikAlani": "Küçük Hayvan",
    "telefon": null,
    "hizmetler": ["Genel Muayene", "Kuduz Aşısı", "Diş Temizliği"]
  }
]
```

### Örnek İstek ve Cevap (`GET /api/klinik/ciro-raporu`)
```json
[
  {
    "hizmetAdi": "Diş Temizliği",
    "randevuSayisi": 1,
    "toplamCiro": 900.00
  }
]
```

---

## 5. Yapay Zekâ Entegrasyonu — MCP Sunucusu

Uygulama `/mcp` ucundan **Streamable HTTP** üzerinden MCP sunucusu sunar. Uç nokta ASP.NET Core yetkilendirmesi (`McpPolicy`: Cookie veya HTTP Basic Auth) ile korunur ve araçlar yalnızca kimliği doğrulanan kullanıcının verilerine erişir.

| Araç Adı | Tür | Açıklama |
| :--- | :--- | :--- |
| `uygun_saatler(hizmetId, tarih)` | Okuma | Belirtilen hizmet ve tarih için boş hekim ve saatleri listeler |
| `asi_takvimi(hayvanAdi)` | Okuma | Kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döner |
| `hayvanlarim()` | Okuma | Kullanıcının kayıtlı evcil hayvanlarını ID bilgileriyle listeler |
| `randevu_olustur(evcilHayvanId, veterinerId, hizmetId, randevuTarihi)` | Yazma | `"Bekliyor"` durumunda randevu oluşturur; çakışma varsa sebebini açıklar |

### MCP Inspector Test Ekran Görüntüleri
[docs/screenshots/mcp-inspector.png]
[docs/screenshots/mcp-inspector1.png]
[docs/screenshots/mcp-inspector2.png]