# PawCare - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Proje Başlığı:** PawCare - Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası:** B241210044
- **Ad Soyad:** Sıla Yılmaz
- **Ders Grubu:** 1. Öğretim A Grubu
- **GitHub Bağlantısı:** https://github.com/sila1508/vetklinik_web

---

## 1. Proje Tanıtımı

**PawCare**, veteriner kliniklerinin randevu planlama, hekim çalışma saatleri ve hizmet eşleşmeleri yönetimi, hasta (evcil hayvan) profili, aşı ekleme/düzenleme ve takibi ile muayene/rapor süreçlerini yönetmek için geliştirilmiş bir web uygulamasıdır.

- **Mimari ve Veri Katmanı:** ASP.NET Core MVC (.NET 9.0), Entity Framework Core (Code First) ve SQLite (`vetclinic.db`) kullanır; `SeedData` ile başlangıç verilerini oluşturur.
- **Kimlik ve Yetkilendirme:** ASP.NET Core Identity ile `Admin`, `Veteriner` ve `Üye / Hasta Sahibi` rolleri sunar.
- **Servis ve İş Kuralları Katmanı:** Randevu uygunluk/çakışma ve oluşturma işlemleri `RandevuService`, aşı geçmişi ve yaklaşan aşı sorguları `AsiService`, MCP uç noktası erişim denetimi ise `McpAuthHandler` üzerinden yürütülür.
- **Doğrulama ve Arayüz:** ViewModel (`*VM`) kullanımı, `[BuyukHarfleBaslar]` ve `[GelecekTarih]` attribute'leri, `IValidatableObject` kontrolleri, PRG (`TempData`) akışı, `<fiyat>` ve `<durum-rozeti>` Tag Helper'ları, `tr-TR` doğrulama desteği (`dogrulama-tr.js`) ile Bootstrap 5.3 arayüzü içerir.
- **Entegrasyonlar:** RESTful Web API uç noktaları ve yetkilendirme korumalı `/mcp` üzerinden erişilen Model Context Protocol (MCP) sunucusu barındırır.

### Kullanılan Teknolojiler
- .NET 9.0, C#, ASP.NET Core MVC
- Entity Framework Core, SQLite, ASP.NET Core Identity
- Bootstrap 5.3, Bootstrap Icons, jQuery Validation
- RESTful Web API, `ModelContextProtocol.AspNetCore`

---

## 2. Çalıştırma ve Varsayılan Hesaplar

1. `VetClinic.sln` dosyasını **Visual Studio 2022** ile açın.
2. Başlatma profilini seçip `F5` ile çalıştırın.
3. İlk çalıştırmada SQLite veritabanı (`vetclinic.db`) ve başlangıç kayıtları otomatik oluşturulur.

| Rol | E-Posta | Şifre | Yetki Kapsamı |
|---|---|---|---|
| **Admin** | `ogrencinumarasi@sakarya.edu.tr` | `sau` | Tüm yönetim sayfaları, kullanıcı rolleri, klinik/hekim/hizmet yönetimi, raporlar |
| **Veteriner** | `fatmayilmaz@sakarya.edu.tr` | `Vet123!` | Randevu onay/red, muayene/teşhis/tedavi notları |
| **Üye / Hasta Sahibi** | `demo@sakarya.edu.tr` | `Demo123!` | Evcil hayvan yönetimi, aşı ekleme/düzenleme/takip, randevu oluşturma ve görüntüleme |

---

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Hayvan : "sahip olur (SahipId)"
    ApplicationUser ||--o{ Randevu : "talep eder (SahipId)"

    Klinik ||--o{ Hekim : "bünyesinde barındırır (KlinikId)"
    Klinik ||--o{ Hizmet : "sunar (KlinikId)"

    Hekim ||--o{ HekimHizmet : "verebildiği hizmetler (HekimId)"
    Hizmet ||--o{ HekimHizmet : "sunan hekimler (HizmetId)"

    Hekim ||--o{ HekimMusaitlik : "çalışma saatleri (HekimId)"
    Hekim ||--o{ Randevu : "muayene eder (HekimId)"

    Hizmet ||--o{ Randevu : "kapsar (HizmetId)"

    Hayvan ||--o{ AsiKaydi : "aşılanır (HayvanId)"
    Hayvan ||--o{ Randevu : "randevu alır (HayvanId)"

    Randevu ||--o| MuayeneNotu : "sonucunda oluşur (RandevuId)"

    ApplicationUser {
        string Id PK
        string UserName
        string Email
    }

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
    }

    Hekim {
        int Id PK
        int KlinikId FK
        string AdSoyad
        string Uzmanlik
        bool AktifMi
    }

    HekimHizmet {
        int HekimId PK,FK
        int HizmetId PK,FK
    }

    HekimMusaitlik {
        int Id PK
        int HekimId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }

    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
    }

    Hayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
    }

    AsiKaydi {
        int Id PK
        int HayvanId FK
        string AsiAdi
        date UygulanmaTarihi
        date SonrakiDozTarihi
        string Notlar
    }

    Randevu {
        int Id PK
        string SahipId FK
        int HayvanId FK
        int HekimId FK
        int HizmetId FK
        datetime TarihSaat
        int Durum
        string Not
    }

    MuayeneNotu {
        int Id PK
        int RandevuId FK
        string Teshis
        string Tedavi
        string ReceteNotu
    }
```

- **`ApplicationUser`:** Kimlik ve rol yönetimi sağlar; kullanıcının sahip olduğu `Hayvan` ve oluşturduğu `Randevu` kayıtlarıyla ilişkilidir.
- **`Klinik`, `Hekim`, `HekimHizmet`, `HekimMusaitlik`, `Hizmet`:** Kliniğe bağlı hekim ve hizmetleri, hekim-hizmet eşleşmelerini (`HekimHizmet`), hekim çalışma saatlerini (`HekimMusaitlik`) ve randevu uygunluk/çakışma kurallarını tanımlar.
- **`Hayvan`, `AsiKaydi`, `Randevu`, `MuayeneNotu`:** Evcil hayvan profillerini, aşı geçmişi/düzenleme ve yaklaşan dozları, randevu kayıtlarını ve muayene sonrası teşhis/tedavi/reçete notlarını tutar.

---

## 4. RESTful Web API Uç Noktaları ve Test Ekran Görüntüleri

| HTTP Metodu | Uç Nokta | Açıklama |
|---|---|---|
| `GET` | `/api/hekimapi` | Aktif hekimleri listeler |
| `GET` | `/api/hekimapi/{id}` | Tekil hekim detayını getirir |
| `GET` | `/api/hekimapi/musait?tarih=yyyy-MM-dd&hizmetId=1` | Belirli tarih ve hizmet için müsait hekimleri döndürür |
| `GET` | `/api/randevuapi` | Randevuları listeler |
| `GET` | `/api/randevuapi/{id}` | Tekil randevu detayını getirir |
| `POST` | `/api/randevuapi` | Çakışma kontrolü ile randevu oluşturur |
| `GET` | `/api/randevuapi/rapor` | Hizmet bazlı randevu sayısı ve ciro raporunu döndürür |
| `GET` | `/api/asiapi/{hayvanAdi}` | Hayvanın aşı geçmişini getirir |
| `GET` | `/api/asiapi/yaklasan` | Yaklaşan/geciken aşıları listeler |

### REST API Test Ekran Görüntüleri

![REST API İstek ve Cevap Ekran Görüntüsü](screenshots/rest-api-test1.png)
![REST API İstek ve Cevap Ekran Görüntüsü](screenshots/rest-api-test2.png)

---

## 5. MCP Sunucusu, Araçlar ve Test Ekran Görüntüleri

Uygulama `/mcp` uç noktasında Streamable HTTP üzerinden MCP araçları sunar ve erişim kontrolü `McpAuthHandler` ile sağlanır:

| Araç Adı | Parametreler | Açıklama |
|---|---|---|
| `uygun_saatler` | `hizmetId`, `tarih` | İlgili hizmet ve tarih için uygun saatleri döndürür |
| `asi_takvimi` | `hayvanAdi` | Evcil hayvanın aşı geçmişini ve yaklaşan aşılarını getirir |
| `randevu_olustur` | `hayvanId`, `hekimId`, `hizmetId`, `tarihSaat`, `sahipId`, `not` | Yeni randevu kaydı oluşturur |

### MCP İstemcisi (MCP Inspector) Test Ekran Görüntüsü

![MCP Inspector asi_takvimi Çağrısı](screenshots/mcp-asi-takvimi.png)

---

## 6. Uygulama Ekran Görüntüleri

![Ana Sayfa](screenshots/anasayfa.png)

![Giriş/Kayıt Ekranı](screenshots/kayit.png)

![Hizmetler](screenshots/hizmetler.png)

![Evcil Hayvanlar](screenshots/hayvanlar.png)

![Hekimler](screenshots/hekimler.png)

![Randevu Ekranı](screenshots/randevu.png)

![Yönetim ve Rapor Ekranı](screenshots/yonetim-paneli.png)

![Kullanıcılar ve Rol Yönetimi](screenshots/kullanicilar.png)