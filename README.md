# Veteriner Kliniği Randevu ve Hasta Takip Sistemi (MCP & REST API Destekli)

* **Öğrenci Numarası:** b211210008
* **Adı Soyadı:** Sena Aksu
* **Ders Grubu:** 1-A
  

## Proje Hakkında

Sistem; klinik hizmetlerini, veteriner hekimlerin uzmanlık alanlarını ve müsaitlik takvimlerini, hayvan sahiplerinin evcil hayvan profillerini, aşı takvimlerini, muayene notlarını ve zaman çakışması kontrollü randevu süreçlerini uçtan uca yönetir. Ayrıca projeye entegre edilen **REST API** ve **MCP (Model Context Protocol)** sunucusu sayesinde yapay zekâ asistanları (Claude Desktop, VS Code, MCP Inspector) doğrudan sistemdeki servis katmanıyla haberleşerek aşı takvimi sorgulama, uygun randevu saatlerini listeleme ve yeni randevu oluşturma işlemlerini gerçekleştirebilmektedir.

## Kullanılan Teknolojiler
* **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
* **Veritabanı & ORM:** Entity Framework Core (Code First, Migrations), LINQ
* **Güvenlik:** ASP.NET Core Identity (Rol Bazlı Yetkilendirme & IDOR Koruması)
* **Yapay Zekâ Entegrasyonu:** ModelContextProtocol.AspNetCore (MCP C# SDK)
* **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery
