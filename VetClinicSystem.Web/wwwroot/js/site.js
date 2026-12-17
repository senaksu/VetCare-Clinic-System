// VetClinicSystem ortak istemci etkileşimleri
document.addEventListener("DOMContentLoaded", function () {
    // Başarı bildirimlerini 5 saniye sonra yumuşakça kapat
    document.querySelectorAll(".alert[data-auto-dismiss='true']").forEach(function (el) {
        setTimeout(function () {
            if (typeof bootstrap !== "undefined" && bootstrap.Alert) {
                bootstrap.Alert.getOrCreateInstance(el).close();
            }
        }, 5000);
    });
});
