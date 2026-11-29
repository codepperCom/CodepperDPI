# Geçit — tasarım (kısa)

"Geçit" geçici isim; beğenmezsen değiştiririz.

## Amaç
Türkiye'de engelli siteleri ve uygulamaları (Discord dahil) tek tuşla açan, Windows 10 ve 11'de çalışan kişisel bir uygulama. Oyun oynarken ping artmayacak, bağlantı kopmayacak.

## Hedefler
- Tek pencere: büyük Aç/Kapa düğmesi ve durum göstergesi.
- Sistem tepsisi simgesi: sağ tıkla aç/kapa/çıkış; pencere kapatılınca tepside kalır.
- 3-4 hazır profil (servis sağlayıcıya göre farklı ayar) ve "Otomatik bul": profilleri sırayla dener, discord.com'a ulaşabilen ilkini seçer.
- Açtıktan sonra kendi kendini test eder, çalışıyor/çalışmıyor diye gösterir.
- İsteğe bağlı "Windows açılışında başlat".
- Kapatınca ve çıkınca her şeyi eski haline döndürür (motor durur, DNS geri alınır).
 
## Kapsam dışı
- Kurulum sihirbazı, otomatik güncelleme.
- Site listesi düzenleme ekranı.
- Roblox için tünel modu: önce zapret ile denenir, açılmazsa ayrı iş olarak eklenir.

## Olmaması gerekenler
- Bütün trafiği tünele sokmak (ping artar).
- Kapatıldığında arkada çalışan bir şey ya da değişmiş DNS bırakmak.

## Yaklaşımlar
- **A) zapret (seçildi):** sadece bağlantının ilk paketine dokunur, UDP'yi de destekler, güncel, Win 11'de sorunsuz. Eksisi: ayarı sağlayıcıya göre değişir, bu yüzden profiller var.
- **B) GoodbyeDPI:** UDP yok, geliştirmesi durmuş, Win 11 sorunları buradan.
- **C) WARP tüneli:** her şeyi açar ama ping artar.

## Nasıl yapılacak (benim kararlarım)
- **Motor:** zapret'in resmi Windows paketi (winws.exe + WinDivert sürücüsü). Uygulama bunu arka planda başlatıp durdurur.
- **Arayüz:** C# WinForms, .NET Framework 4.8. Windows 10 ve 11'de hazır kurulu olduğu için tek küçük exe olur, ek kurulum istemez.
- **Yönetici izni:** sürücü bunu gerektirir; uygulama açılırken bir kez sorar.
- **Açılışta başlatma:** Zamanlanmış Görev ile (yönetici izniyle sessiz başlar).
- **DNS:** açıkken ağ bağdaştırıcısının DNS'ini 1.1.1.1 / 8.8.8.8 yapar, kapatınca eskisini geri yükler.

## Bilinen riskler
- **Roblox:** engeli IP seviyesindeyse zapret açamaz; denemeden bilinmez.
- **DNS:** bazı sağlayıcılar düz DNS'i de yönlendirir. O durumda şifreli DNS eklemek gerekir (sonraki iş).
- **Antivirüs:** WinDivert sürücüsünü bazı antivirüsler "riskli araç" diye işaretler; istisna eklemek gerekebilir.
- **Motorun indirilmesi:** zapret paketini GitHub'dan indirmek gerekiyor; bunu senin onayınla yaparım ya da sen indirirsin.
