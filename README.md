# Dost Klinik — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Alan | Bilgi |
| :--- | :--- |
| **Proje Başlığı** | Veteriner Kliniği Randevu ve Hasta Takip Sistemi (Dost Klinik) |
| **Öğrenci Numarası, Adı Soyadı** | `B211210008` — Sena Aksu |
| **Ders Grubu** | 1-A |
| **GitHub Bağlantısı** | [https://github.com/senaksu/VetCare-Clinic-System](https://github.com/senaksu/VetCare-Clinic-System) |

---

## 1. Proje Hakkında

**Dost Klinik**, çok şubeli veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını, haftalık mesai/öğle arası ve tarih bazlı saatlik izin takvimlerini, evcil hayvanların muayene ile aşı geçmişlerini ve hayvan sahiplerinin online randevu süreçlerini tek merkezden yöneten tam kapsamlı bir **ASP.NET Core MVC (.NET 10 LTS)** web uygulamasıdır.

Uygulama aynı zamanda **DTO tabanlı REST API** uçları ve resmî **`ModelContextProtocol.AspNetCore`** SDK'sı ile inşa edilmiş kimlik doğrulamalı bir **MCP (Model Context Protocol)** sunucusu barındırır. Bu sayede hayvan sahipleri Claude Desktop, VS Code veya MCP Inspector üzerinden *"Pamuk'un bir sonraki aşısı ne zaman?"* veya *"Yarın aşı uygulaması için boş saat var mı?"* gibi soruları doğrudan kendi yetki kapsamlarında çalıştırabilir.

### Kullanılan Teknolojiler ve Mimari Prensipler
- **Backend & Çatı:** ASP.NET Core MVC (**.NET 10 LTS**), C#
- **Veritabanı & ORM:** SQLite, Entity Framework Core 10 (Code-First, Migrations), LINQ
- **Kimlik Doğrulama & Güvenlik:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye` rolleri), Kaynak Bazlı Yetkilendirme (**IDOR koruması**), Kişisel Bearer Token (`DataProtection`)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (`/mcp` Streamable HTTP uç noktası)
- **Front-End:** HTML5, CSS3, Bootstrap 5, JavaScript, jQuery & jQuery Unobtrusive Validation, Chart.js
- **Tek Doğruluk Kaynağı (Single Source of Truth):** Tüm iş kuralları (süre dahil randevu çakışma hesabı, öğle arası ve tekil izin kontrolü, ücret/süre snapshot koruması, yetki doğrulaması) yalnızca **`Services`** katmanında yazılmıştır. MVC Controller'lar, REST API Controller'lar ve MCP Araçları doğrudan `ApplicationDbContext` çağırmaz; aynı `IService` arayüzlerini kullanır.

---

## 2. Veritabanı Modeli ve Varlık-İlişki (ER) Diyagramı

Veritabanı modeli 10 temel domain tablosu ve ASP.NET Core Identity tablolarından oluşur:

- **`ApplicationUser` ↔ `Veterinarian` (1–1):** Sisteme giriş yapan her veteriner hekimin birebir kullanıcı hesabı bulunur.
- **`ApplicationUser` → `Pet` (1–N):** Her hayvan sahibi birden fazla evcil hayvan kaydedebilir.
- **`Clinic` → `ClinicService` / `Veterinarian` / `Appointment` (1–N):** Çoklu klinik şubeleri, çalışma saatleri ve şubeye özel hizmet/ücret tanımları desteklenir.
- **`Veterinarian` ↔ `ClinicService` (`VeterinarianService`, M–N):** Hekimler yalnızca uzmanlık yetkisi tanımlanmış hizmetler için randevu alabilir.
- **`Veterinarian` → `VeterinarianAvailability` & `VeterinarianBlockedSlot` (1–N):** Haftalık mesai + rutin öğle arası (`BreakStartTime` / `BreakEndTime`) ve belirli bir tarihe özel saatlik izin/bloklama istisnaları tutulur.
- **`Pet` → `VaccinationRecord` & `Appointment` (1–N):** Evcil hayvanın geçmiş, yaklaşan ve gecikmiş aşı kayıtları ile randevuları izlenir. Randevu oluştuğunda o anki hizmet süresi ve ücreti (`DurationMinutesSnapshot`, `PriceSnapshot`) kopyalanarak geçmiş ciro raporları fiyat değişimlerinden korunur.
- **`Appointment` ↔ `ExaminationNote` (1–1):** Onaylanan/tamamlanan randevulara yalnızca ilgili veteriner hekim teşhis ve tedavi notu girebilir.

![Veritabanı ER Diyagramı](docs/screenshots/mermaid-diagram.svg)

<details>
<summary><strong>Mermaid ER Diyagramı Kaynak Kodu (Görüntülemek için tıklayın)</strong></summary>

```mermaid
erDiagram
    ApplicationUser ||--o| Veterinarian : "1-1 Hekim Hesabi"
    ApplicationUser ||--o{ Pet : "1-N Sahip"
    Clinic ||--o{ ClinicService : "1-N Hizmetler"
    Clinic ||--o{ Veterinarian : "1-N Hekimler"
    Clinic ||--o{ Appointment : "1-N Randevular"
    Veterinarian ||--o{ VeterinarianService : "M-N Yetkili Hizmet"
    ClinicService ||--o{ VeterinarianService : "M-N Sunan Hekim"
    Veterinarian ||--o{ VeterinarianAvailability : "1-N Haftalik Mesai ve Ogle Arasi"
    Veterinarian ||--o{ VeterinarianBlockedSlot : "1-N Tarih Bazli Saatlik Izin"
    Veterinarian ||--o{ Appointment : "1-N Atanan Randevu"
    Pet ||--o{ VaccinationRecord : "1-N Asi Gecmisi"
    Veterinarian ||--o{ VaccinationRecord : "1-N Uygulayan Hekim"
    Pet ||--o{ Appointment : "1-N Hasta Randevusu"
    ClinicService ||--o{ Appointment : "1-N Secilen Hizmet"
    Appointment ||--o| ExaminationNote : "1-1 Muayene Notu"

    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        TimeSpan OpeningTime
        TimeSpan ClosingTime
        bool IsActive
    }

    ClinicService {
        int Id PK
        int ClinicId FK
        string Name
        int DurationMinutes
        decimal Price
        bool IsActive
    }

    Veterinarian {
        int Id PK
        string UserId FK
        int ClinicId FK
        string FullName
        string Specialty
        bool IsActive
    }

    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        DayOfWeek DayOfWeek
        TimeSpan StartTime
        TimeSpan EndTime
        TimeSpan BreakStartTime
        TimeSpan BreakEndTime
        bool IsAvailable
    }

    VeterinarianBlockedSlot {
        int Id PK
        int VeterinarianId FK
        DateTime BlockedDate
        TimeSpan StartTime
        TimeSpan EndTime
        string Reason
    }

    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        DateTime BirthDate
        decimal WeightKg
        string PhotoUrl
    }

    VaccinationRecord {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        string VaccineName
        DateTime AdministeredDate
        DateTime NextDueDate
        string Notes
    }

    Appointment {
        int Id PK
        int ClinicId FK
        int PetId FK
        int VeterinarianId FK
        int ClinicServiceId FK
        DateTime AppointmentDate
        TimeSpan StartTime
        TimeSpan EndTime
        int DurationMinutesSnapshot
        decimal PriceSnapshot
        AppointmentStatus Status
    }

    ExaminationNote {
        int Id PK
        int AppointmentId FK
        int VeterinarianId FK
        string Diagnosis
        string TreatmentNotes
        DateTime CreatedAt
    }
```

</details>

### Veritabanı Tablo Yapısı (SQLite Code-First Migration Çıktısı)
![SQLite Veritabanı Tabloları](docs/screenshots/db.png)

---

## 3. Uygulama Ekran Görüntüleri

### 3.1. Kimlik Doğrulama ve Hayvan Sahibi Kaydı
Kullanıcılar rol bazlı yönlendirme sağlayan giriş ekranından oturum açabilir veya yeni hayvan sahibi (`Uye`) hesabı oluşturabilir. Hem istemci (jQuery Validation) hem sunucu (`ModelState`) doğrulaması aktiftir.

| Giriş Ekranı (`/Account/Login`) | Üye Olma Ekranı (`/Account/Register`) |
| :---: | :---: |
| ![Giriş Yap](docs/screenshots/giris.png) | ![Üye Ol](docs/screenshots/uyeol.png) |

---

### 3.2. Admin (Klinik Yöneticisi) Paneli
Admin rolü; çoklu klinik şubelerini, hizmet ve ücret tarifelerini, veteriner hekim kadrosunu, onay bekleyen tüm randevuları, korumalı kullanıcı/rol atamalarını ve LINQ tabanlı çok aylı ciro analizlerini yönetir.

#### Klinik Yönetim Özeti (`/AdminDashboard`)
![Admin Genel Bakış](docs/screenshots/admin1.png)

#### Çoklu Klinik ve Çalışma Saatleri Yönetimi (`/Clinics`)
![Admin Klinikler](docs/screenshots/adminklinik.png)

#### Kullanıcılar ve Korumalı Rol Yönetimi (`/Users`)
Aktif yöneticinin kendi yetkisini yanlışlıkla düşürerek sistemi kilitlemesi hem arayüz hem servis katmanında engellenmiştir (`Aktif Yönetici - Korumalı`).
![Kullanıcılar ve Roller](docs/screenshots/kullaniciroller.png)

#### Klinik Raporları ve Çift Eksenli Ciro Analizi (`/AdminDashboard/Reports`)
![Ciro ve Randevu Raporları](docs/screenshots/cirorapor.png)

---

### 3.3. Veteriner Hekim Paneli
Veteriner hekimler yalnızca kendilerine atanmış randevuları ve hastaları görür; bekleyen talepleri onaylar/reddeder, kendi çalışma/öğle arası/saatlik izin takvimini yönetir ve tamamlanan muayenelere klinik not girer.

#### Hekim Günlük Özeti ve Onay Bekleyen Talepler (`/VetPanel`)
![Veteriner Günlük Özet](docs/screenshots/doktorpanel1.png)

#### Hekim Randevu Yönetimi (`/Appointments`)
![Veteriner Randevu Yönetimi](docs/screenshots/doktorpanel2.png)

#### Hekim Hasta Listesi (`/Pets`)
![Veteriner Hasta Listesi](docs/screenshots/petliste.png)

---

### 3.4. Üye (Hayvan Sahibi) Paneli ve Akıllı Randevu Sihirbazı
Hayvan sahipleri evcil hayvan profillerini, dinamik gün sayaçlı (`X gün gecikti` / `X gün kaldı`) aşı hatırlatmalarını, geçmiş muayene notlarını ve tüm gün slot matrisini (müsait, dolu, öğle arası, hekim izinli, süre taşması nedenleriyle) görüntüler.

#### Üye Ana Sayfa Özeti (`/MemberDashboard`)
![Üye Ana Sayfa](docs/screenshots/uyeanasayfa.png)

#### 4 Adımlı Randevu Sihirbazı ve Dolu/Taşan Saat Gösterimi (`/Appointments/Create`)
REST API (`/api/veterinarians/available`) üzerinden dinamik olarak yüklenen günlük saat çizelgesinde dolu, öğle arası, izinli ve hizmet süresinin taştığı saatler üzeri çizgili gösterilir; tıklandığında neden seçilemediği kullanıcıya açıklanır.
![Randevu Planlama Sihirbazı](docs/screenshots/uyerandevual.png)

#### Randevularım Listesi (`/Appointments`)
![Üye Randevularım](docs/screenshots/uyerandevulistesi.png)

#### Muayene Kayıtları Geçmişi (`/Examinations`)
![Muayene Kayıtları](docs/screenshots/uyemuayenekayit.png)

---

### 3.5. Kaynak Bazlı Yetkilendirme ve IDOR Koruması (`403 Forbidden`)
Bir üye veya veteriner hekim, tarayıcı adres çubuğundan `id` değerini değiştirerek başka bir kullanıcıya ait evcil hayvana, aşı kaydına veya randevuya erişmeye çalıştığında servis katmanı isteği reddeder ve `403 Yetkisiz Erişim` ekranı döner.

![403 Yetkisiz Erişim Koruması](docs/screenshots/403yetkisizerisim.png)

---

## 4. REST API Uçları ve Örnek DTO İstek / Cevap Çıktıları

REST API katmanı asla doğrudan veritabanı varlığı (`Entity`) döndürmez; yalnızca **DTO** döndürür ve LINQ filtreleriyle birlikte doğru HTTP durum kodlarını (`200 OK`, `201 Created`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`, `409 Conflict`) kullanır.

| Metot | Uç Nokta | Açıklama |
| :--- | :--- | :--- |
| `GET` | `/api/clinics` | Aktif klinikleri çalışma saatleri ve hekim/hizmet sayılarıyla listeler |
| `GET` | `/api/clinics/{clinicId}/services` | Seçilen kliniğin hizmetlerini, süre ve ücretlerini döndürür |
| `GET` | `/api/veterinarians?clinicId=&serviceId=&activeOnly=` | LINQ filtreleriyle veteriner hekimleri ve uzmanlıklarını listeler |
| `GET` | `/api/veterinarians/available?serviceId=&date=&veterinarianId=` | Seçilen tarih ve hizmet süresine göre uygun hekimleri, boş saatleri ve dolu/öğle arası/izinli slot nedenlerini hesaplar |
| `GET` | `/api/pets/{petId}/vaccinations?upcomingOnly=` | İlgili hayvanın geçmiş ve yaklaşan/gecikmiş aşılarını IDOR kontrolüyle getirir |
| `GET` / `POST` | `/api/appointments` | Yetkili kullanıcının randevularını filtreler veya çakışma kontrolüyle `201 Created` (`Bekliyor`) randevu oluşturur |
| `GET` | `/api/reports/summary` & `/api/reports/services-revenue` | Hizmet türüne göre randevu sayısı, aylık trend ve gerçekleşen ciro raporunu üretir |

### Canlı API DTO Çıktısı (`GET /api/veterinarians/available?serviceId=2&date=2026-12-24`)
![REST API Uygun Saatler DTO Çıktısı](docs/screenshots/api-available.png)

### Örnek İstek ve Cevap (`POST /api/appointments`)

**İstek:**
```http
POST /api/appointments HTTP/1.1
Host: localhost:5000
Content-Type: application/json

{
  "petId": 1,
  "clinicServiceId": 2,
  "veterinarianId": 1,
  "appointmentDate": "2026-12-25",
  "startTime": "10:30:00",
  "notes": "Yıllık karma aşı kontrolü"
}
```

**Başarılı Cevap (`201 Created`):**
```json
{
  "id": 10,
  "clinicId": 1,
  "clinicName": "Sakarya Merkez Veteriner Kliniği",
  "petId": 1,
  "petName": "Pamuk",
  "petSpecies": "Kedi",
  "veterinarianId": 1,
  "veterinarianName": "Vet. Hek. Ayşe Demir",
  "clinicServiceId": 2,
  "serviceName": "Aşı Uygulaması",
  "appointmentDate": "2026-12-25T00:00:00",
  "startTime": "10:30:00",
  "endTime": "10:50:00",
  "durationMinutes": 20,
  "price": 600.00,
  "status": 0,
  "statusLabel": "Bekliyor"
}
```

**Çakışma Cevabı (`409 Conflict`):**
```json
{
  "message": "Vet. Hek. Ayşe Demir için 12:30-13:30 aralığı öğle arası olduğu için 12:15-12:35 (20 dk) aralığına randevu oluşturulamaz. Aynı gün için uygun alternatif saatler: 09:00 - 09:20, 09:15 - 09:35, 09:30 - 09:50."
}
```

---

## 5. Yapay Zekâ Entegrasyonu — MCP (Model Context Protocol) Sunucusu

Resmî `ModelContextProtocol.AspNetCore` paketiyle sunulan `/mcp` (`Streamable HTTP`) uç noktası `McpPolicy` ile korunmaktadır. Her kullanıcı kendi `Profil -> Erişim Anahtarı Yönetimi` (`/McpInfo`) ekranından kişisel Bearer Token üretebilir; çağrılan tüm araçlar MVC ve REST API ile **aynı Servis Katmanını** kullanır ve yalnızca kimliği doğrulanmış kullanıcının verilerine erişir.

| MCP Aracı | Tür | Açıklama |
| :--- | :--- | :--- |
| `uygun_saatler(hizmetId, tarih, veterinerId?)` | Okuma | Seçilen tarih ve hizmet için uygun hekimleri, boş saatleri ve kapalı slot nedenlerini döndürür |
| `asi_takvimi(hayvanAdi)` | Okuma | Kullanıcının kendi evcil hayvanının geçmiş, yaklaşan ve gecikmiş aşı kayıtlarını döndürür |
| `randevu_olustur(evcilHayvanId, hizmetId, veterinerId, tarih, saat, notlar?)` | **Veri Yazan** | Mesai, öğle arası, tekil izin ve süre çakışma kurallarını doğrulayarak `Bekliyor` durumunda randevu oluşturur |
| `evcil_hayvanlarim()` | Okuma | Kullanıcının yetkili olduğu evcil hayvan profillerini kimlik bilgileriyle listeler |
| `hizmetleri_listele(klinikId?)` | Okuma | Aktif klinik şubelerini, hizmet sürelerini ve ücretlerini listeler |

### Uygulama İçi Kişisel MCP Erişim Anahtarı Ekranı (`/McpInfo`)
![Kişisel MCP Erişim Anahtarı](docs/screenshots/mcp.png)

### MCP Inspector İstemcisinden Canlı Araç Çağrısı (`asi_takvimi`)
![MCP Inspector Araç Çağrısı](docs/screenshots/mcp-inspector.jpg)

---

## 6. Kurulum, Çalıştırma ve Hazır Test Hesapları

> Hassas bağlantı parolaları veya API anahtarları kaynak kodda ve repoda yer almaz (`.gitignore` ile veritabanı ve yerel gizli ayar dosyaları dışlanmıştır). Uygulama ilk çalıştırıldığında `DbInitializer` migrasyonları otomatik uygular ve zorunlu Admin hesabıyla birlikte örnek test verilerini yükler.

```powershell
# 0. Depoyu klonla
git clone https://github.com/senaksu/VetCare-Clinic-System.git
cd VetCare-Clinic-System

# 1. Paketleri yükle ve çözümü derle
dotnet restore
dotnet build

# 2. 30 senaryoluk otomatik iş kuralı, IDOR ve takvim/çakışma testlerini çalıştır
dotnet run --project VetClinicSystem.Tests

# 3. Web uygulaması, REST API ve MCP sunucusunu başlat (http://localhost:5000)
dotnet run --project VetClinicSystem.Web
```

| Rol | Kullanıcı Adı / E-posta | Şifre | Kapsam |
| :--- | :--- | :--- | :--- |
| **Admin** | `b211210008@sakarya.edu.tr` | `sau` | Tüm klinikler, hizmetler, hekimler, roller ve ciro raporları |
| **Veteriner** | `dr.ayse@vetclinic.local` | `Vet123!` | Sakarya Merkez — Küçük Hayvan ve İç Hastalıkları |
| **Veteriner** | `dr.mehmet@vetclinic.local` | `Vet123!` | Sakarya Merkez — Cerrahi ve Diş Hekimliği |
| **Veteriner** | `dr.zeynep@vetclinic.local` | `Vet123!` | Serdivan Dost — Egzotik Hayvan ve Dermatoloji |
| **Üye** | `ahmet@example.com` | `Uye123!` | Hayvan Sahibi (`Pamuk`, `Karabaş`) |
| **Üye** | `elif@example.com` | `Uye123!` | Hayvan Sahibi (`Limon`) |
