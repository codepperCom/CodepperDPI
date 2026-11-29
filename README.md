# Codepper DPI

Türkiye'de erişime kapalı siteleri ve uygulamaları (Discord, Roblox vb.) tek tuşla açan Windows uygulaması. VPN değildir: trafiğini başka bir sunucudan geçirmez, bu yüzden oyunlarda ping artmaz.

<p align="center"><img src="docs/ekran-goruntusu.png" alt="Codepper DPI ekran görüntüsü" width="320"></p>

## Özellikler

- Tek tuşla aç/kapa, sistem tepsisinde çalışır
- Türk Telekom, Superonline, Kablonet, Turkcell ve Vodafone için hazır profiller
- **Otomatik bul**: profilleri sırayla dener, çalışanı seçer
- Şifreli DNS (DoH): sağlayıcının DNS'e müdahalesini aşar
- Windows açılışında başlatma
- Kapatınca her şeyi eski haline döndürür (motor durur, DNS geri gelir)

## Gereksinimler

- Windows 10 veya Windows 11, 64-bit Intel/AMD işlemci (ARM cihazlar desteklenmez)
- Yönetici izni (ağ sürücüsü ve DNS ayarı için)

## Kurulum

1. [Releases](../../releases) sayfasından son `CodepperDPI-vX.Y.Z.zip` dosyasını indir ve bir klasöre çıkar.
2. `kur.bat` dosyasına çift tıkla, yönetici iznine **Evet** de.
3. Masaüstündeki **Codepper DPI** kısayolundan aç.

Kurmadan kullanmak istersen klasördeki `CodepperDPI.exe` dosyasını doğrudan çalıştırabilirsin. Kaldırmak için kurulu klasördeki `kaldir.bat` dosyasını çalıştır.

## Kullanım

1. WARP, GoodbyeDPI veya başka bir zapret kurulumu varsa önce onu kapat; aynı sürücüyü kullandıkları için çakışırlar.
2. Ortadaki düğmeye bas. Alt satırda yeşil nokta ve "discord.com erişilebilir" yazısı çıkmalı.
3. Çıkmazsa **Otomatik bul**'a bas ya da listeden başka bir profil seç.
4. Pencereyi kapatmak uygulamayı tepsiye gizler. Tamamen kapatmak için tepsi simgesine sağ tıklayıp **Çıkış** de.

Bir site bozuk açılırsa adresini `engine\exclude.txt` dosyasına yeni bir satır olarak ekle ve uygulamayı kapatıp aç; uygulama o siteye dokunmaz.

## Sorun giderme

| Belirti | Çözüm |
|---|---|
| "Motor başlatılamadı" | Antivirüs `WinDivert64.sys` dosyasını engelliyor olabilir. Kurulum klasörünü istisnalara ekle. |
| Windows 11'de uygulama hiç açılmıyor | Akıllı Uygulama Denetimi (Smart App Control) imzasız uygulamaları engeller. Windows Güvenliği > Uygulama ve tarayıcı denetimi altından kapat. |
| "53 numaralı port kullanımda" | Başka bir DNS programı çalışıyor. Onu kapat ya da "Şifreli DNS kullan" anahtarını kapat. |
| Açık görünüyor ama Discord açılmıyor | Discord'u tepsiden tamamen kapatıp yeniden aç; eski adresi hatırlıyor olabilir. |
| Uygulama çöktükten sonra internet yavaş | Uygulamayı bir kez açıp kapat; DNS ayarını geri yükler. |

## Nasıl çalışır

- **DPI atlatma:** [zapret](https://github.com/bol-van/zapret) motorunun `winws.exe` aracı, bağlantının yalnızca ilk paketini sağlayıcının inceleme sisteminin tanıyamayacağı biçimde gönderir. Sadece 80/443 portlarına dokunur.
- **Şifreli DNS:** uygulama `127.0.0.1:53` üzerinde küçük bir DNS sunucusu açar ve sorguları HTTPS üzerinden Cloudflare (1.1.1.1) ve Google'a (8.8.8.8) iletir.
- **Dışlama listesi:** bankalar, e-Devlet, Steam, Epic, Riot gibi siteler `exclude.txt` içindedir ve onlara dokunulmaz.

## Kaynaktan derleme

[.NET SDK](https://dotnet.microsoft.com/download) kuruluyken:

```powershell
dotnet build CodepperDPI\CodepperDPI.csproj -c Release -o "dist\Codepper DPI"
```

Uygulama .NET Framework 4.8 hedefler; bu sürüm Windows 10 ve 11'de hazır kuruludur.

## Üçüncü taraf bileşenler

`CodepperDPI/engine` klasöründeki dosyalar bu projeye ait değildir ve kendi lisanslarıyla dağıtılır:

- `winws.exe` — [zapret](https://github.com/bol-van/zapret) v72.13, MIT lisansı
- `WinDivert.dll`, `WinDivert64.sys` — [WinDivert](https://github.com/basil00/WinDivert), LGPLv3 / GPLv2
- `cygwin1.dll` — [Cygwin](https://www.cygwin.com/), LGPLv3

Profil ayarları ve dışlama listesi [SplitWire-Turkey](https://github.com/cagritaskn/SplitWire-Turkey) projesinden uyarlanmıştır.

## Sorumluluk

Bu yazılım olduğu gibi sunulur. Kullanımından doğan sorumluluk kullanıcıya aittir; bulunduğun ülkenin yasalarına uymak senin sorumluluğundadır.
