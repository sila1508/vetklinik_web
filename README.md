# PawCare - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

Web Programlama dersi için geliştirilmiş Veteriner Kliniği Randevu ve Hasta Takip Sistemi.

- **Proje Başlığı:** PawCare - Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası:** B241210044
- **Ad Soyad:** Sıla Yılmaz
- **Ders Grubu:** 1. Öğretim A Grubu
- **GitHub Bağlantısı:** https://github.com/sila1508/vetklinik_web

Bu proje, **ASP.NET Core MVC (.NET 9.0)**, **Entity Framework Core**, **SQLite**, **ASP.NET Core Identity**, **RESTful Web API** ve **Model Context Protocol (MCP)** kullanılarak geliştirilmiştir.

---

## Visual Studio ile Çalıştırma

1. Proje klasöründeki `VetClinic.sln` çözüm dosyasını **Visual Studio 2022** ile açın.
2. Üst menüden `https` veya `http` başlatma profilini seçin.
3. `F5` tuşuna basarak uygulamayı başlatın.
4. Uygulama ilk kez çalıştığında `SQLite` veritabanı (`vetclinic.db`) otomatik olarak oluşturulacak ve başlangıç verileri (`SeedData`) yüklenecektir.

---

## Varsayılan Giriş Bilgileri

| Rol | E-Posta | Şifre | Yetki Kapsamı |
|---|---|---|---|
| **Admin** | `ogrencinumarasi@sakarya.edu.tr` | `sau` | Tüm sisteme tam erişim, onay/red, roller, klinikler, hekimler, raporlar |
| **Veteriner** | `drkoce@sakarya.edu.tr` | `Vet123!` | Randevu onay/red, hasta muayene notları ve teşhis/tedavi girişi |
| **Üye / Hasta Sahibi** | `demo@sakarya.edu.tr` | `Demo123!` | Evcil hayvan ekleme, randevu alma, aşı takibi |

---

## Proje Özellikleri

### 1. Mimari ve Doğrulama Yapısı
- **ViewModels:** Over-posting güvenliği için form işlemlerinde Entity yerine ViewModel (`*VM`) kullanımı.
- **Özel Doğrulama (Custom Validation):** `[BuyukHarfleBaslar]` ve `[GelecekTarih]` attribute'leri ile alan düzeyinde kontroller.
- **IValidatableObject:** Çoklu alan mantıksal kuralları (randevu tarihi geçmişte olamaz, kapanış saati açılıştan önce olamaz, sonraki aşı dozu önceki tarihten önce olamaz).
- **Özel Tag Helper'lar:** `<fiyat deger="..." />` ve `<durum-rozeti durum="..." />`.
- **tr-TR Kültür Desteği:** `Program.cs` ve `wwwroot/js/dogrulama-tr.js` ile Türkçe sayı/ondalık doğrulaması.
- **PRG (Post-Redirect-Get):** Form gönderimlerinde çift kayıt önleme ve `TempData` bildirimleri.

### 2. Evcil Hayvan ve Aşı Takibi
- Fotoğraflı evcil hayvan profili oluşturma, düzenleme ve silme.
- Aşı kayıtları (uygulanma tarihi, sonraki doz tarihi, notlar) ve yaklaşan/geciken doz takibi.

### 3. Akıllı Randevu ve Muayene Sistemi
- Hekim çalışma saatleri (`HekimMusaitlik`) ve hizmet süresine göre çakışma kontrolü.
- AJAX destekli dinamik uygun saat listeleme (`/Randevu/MusaitSaatler`).
- Admin ve Veteriner rolleri için randevu onaylama/reddetme ve muayene/teşhis raporu girişi.

### 4. RESTful Web API Uç Noktaları
- `GET /api/hekimapi` : Aktif hekim listesi.
- `GET /api/hekimapi/{id}` : Tekil hekim detayı.
- `GET /api/hekimapi/musait?tarih=yyyy-MM-dd&hizmetId=1` : Belirli tarih ve hizmet için müsait hekimler.
- `GET /api/randevuapi` : Randevu listesi (Admin/Veteriner).
- `GET /api/randevuapi/{id}` : Randevu detayı.
- `POST /api/randevuapi` : Çakışma doğrulamalı randevu oluşturma.
- `GET /api/randevuapi/rapor` : Hizmet bazlı randevu sayısı ve ciro raporu (Admin).
- `GET /api/asiapi/{hayvanAdi}` : Evcil hayvanın aşı geçmişi.
- `GET /api/asiapi/yaklasan` : 30 gün içinde dozu yaklaşan aşılar.

### 5. MCP (Model Context Protocol) Sunucusu
- **Endpoint:** `/mcp`
- **MCP Araçları:**
  - `uygun_saatler(hizmetId, tarih)`
  - `asi_takvimi(hayvanAdi)`
  - `randevu_olustur(hayvanId, hekimId, hizmetId, tarihSaat, sahipId, not)`

---

## Kullanılan Teknolojiler
- **Platform:** .NET 9.0 (C#)
- **Mimari:** ASP.NET Core MVC
- **Veritabanı / ORM:** SQLite & Entity Framework Core (Code First)
- **Kimlik Doğrulama:** ASP.NET Core Identity
- **Ön Yüz:** Bootstrap 5.3, Bootstrap Icons
- **AI Entegrasyonu:** ModelContextProtocol.AspNetCore