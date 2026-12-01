<p align="center">
  <img src="docs/images/banner.png" alt="Clearo: build klasörlerinden, önbelleklerden ve Xcode'dan güvenle yer aç." width="100%">
</p>

<p align="center">
  <a href="../../actions/workflows/ci.yml"><img src="../../actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="../../releases/latest"><img src="https://img.shields.io/badge/indir-son%20s%C3%BCr%C3%BCm-7C3AED" alt="İndir"></a>
  <img src="https://img.shields.io/badge/platform-Windows%20%7C%20macOS-0B0B10" alt="Platform: Windows ve macOS">
  <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10">
  <img src="https://img.shields.io/badge/React-19-149ECA" alt="React 19">
  <a href="LICENSE"><img src="https://img.shields.io/badge/lisans-MIT-green" alt="MIT lisansı"></a>
</p>

<p align="center">
  <a href="README.md">English</a> · <b>Türkçe</b>
</p>

# Clearo

**Clearo, geliştirici makineleri için bir temizlik ve düzen asistanıdır.** Çalışırken biriken
gigabaytları bulur: `bin`/`obj` klasörleri, `node_modules`, Flutter ve Swift build çıktıları,
kullanılmayan NuGet sürümleri, paket önbellekleri, eski Xcode simülatörleri ve DerivedData.
Masaüstü, Belgeler ve İndirilenler klasörlerini düzenler; işlemci ya da bellek uzun süre
yüksek kalırsa sana e-posta gönderir.

Clearo kendi kendine hiçbir şey silmez. Her öneri senin onayını bekler ve işlemlerin çoğu geri
alınabilir: temizlenen klasörler 7 gün karantinada kalır, dosyalar Çöp Kutusu'na ya da Çöp
Sepeti'ne gider, taşınan dosyalar Geçmiş sayfasından yerine döner.

## İçindekiler

- [Neden Clearo](#neden-clearo)
- [Özellikler](#özellikler)
- [Önce güvenlik](#önce-güvenlik)
- [Kurulum](#kurulum)
- [Kaynaktan derle](#kaynaktan-derle)
- [E-posta bildirimleri](#e-posta-bildirimleri-1)
- [Nasıl çalışır](#nasıl-çalışır)
- [Veriler nerede tutulur](#veriler-nerede-tutulur)
- [Geliştirme](#geliştirme)
- [Yol haritası](#yol-haritası)
- [Katkı](#katkı)
- [Lisans](#lisans)

## Neden Clearo

Geliştirici diski hep aynı yollarla dolar. Klonladığın her proje build çıktısını tutar. Her
`npm install` arkasında bir `node_modules` bırakır. NuGet, bir kez indirdiğin her paket
sürümünü saklar. Xcode, test ettiğin her iOS sürümü için bir simülatör tutar.

Bunları elle de temizleyebilirsin; ama nerede olduklarını bilmen ve projenin bugün üzerinde
çalıştığın bir proje olmadığından emin olman gerekir. Clearo bu işi senin yerine yapar:

- Hangi klasörlerin bir sonraki build'de geri geldiğini, yani silinmesinin güvenli olduğunu bilir.
- Git'e bakar: commitlenmemiş değişikliği olan ya da son 30 günde commit attığın, derlediğin
  veya değiştirdiğin bir projeyi hiçbir zaman önceden seçmez.
- Karar vermeden önce her şeyin boyutunu gösterir ve yaptığı her işlemin kaydını tutar.

## Özellikler

### Canlı sistem yüküyle genel bakış

Genel bakış; geri kazanılabilir alanı kategori kategori, canlı işlemci, bellek ve disk etkinliği
grafikleri ve her sürücünün boş alanıyla birlikte gösterir.

<table>
  <tr>
    <td width="50%"><img src="docs/images/overview-dark.png" alt="Koyu temada genel bakış"></td>
    <td width="50%"><img src="docs/images/overview-light.png" alt="Açık temada genel bakış"></td>
  </tr>
  <tr>
    <td align="center"><sub>Koyu tema</sub></td>
    <td align="center"><sub>Açık tema</sub></td>
  </tr>
</table>

### Build artıkları

Clearo proje klasörlerini dolaşır ve bir build ya da restore ile yeniden oluşan çıktıları bulur.

| Proje türü | Nasıl tanınır | Temizlenebilen klasörler |
|---|---|---|
| .NET | `*.csproj`, `*.fsproj`, `*.vbproj` | `bin`, `obj` |
| Node / Angular | `package.json` | `node_modules`, `dist`, `.angular` |
| Flutter | `pubspec.yaml` | `build`, `.dart_tool` |
| Swift paketi | `Package.swift` | `.build` |

Her projenin bir durumu vardır:

| Durum | Anlamı | Önceden seçilir mi? |
|---|---|---|
| **Eski** | 30 gündür commit, build ya da dosya değişikliği yok (ayarlanabilir) | Evet |
| **Aktif** | Son 30 günde kullanılmış | Hayır |
| **Commitlenmemiş** | Git deposunda commitlenmemiş değişiklik var | Hayır |
| **Korunan** | *Koru* ile işaretledin | Hiçbir zaman |

"Son kullanım"; son git commit'i, son build (build klasörlerindeki en yeni dosya) ve son dosya
değişikliğinden en yenisidir. Her gün derlediğin bir proje commit atmasan da aktif sayılır.

<p align="center">
  <img src="docs/images/build.png" alt="Proje türü, son kullanım, boyut ve durumla build artıkları tablosu" width="100%">
</p>

### Paket önbellekleri

- **NuGet:** taranan her .NET projesinin `obj/project.assets.json` dosyasından hangi paket
  sürümlerinin kullanıldığını okur ve `~/.nuget/packages` içinde hiçbir projenin kullanmadığı
  sürümleri listeler. Varsayılan olarak her paketin en yeni sürümüne ve son 14 günde inenlere
  dokunmaz.
- **Diğer önbellekler:** npm, pub (Flutter), Gradle, CocoaPods (macOS) ve Temp klasörlerinin
  boyutunu gösterir; alanın nereye gittiğini görürsün.

<p align="center">
  <img src="docs/images/packages.png" alt="Kullanılmayan NuGet sürümleriyle paket önbellekleri sayfası" width="100%">
</p>

### Xcode ve simülatörler (macOS)

Yalnızca macOS'ta görünen sayfa. Xcode'un `~/Library/Developer` altında bıraktıklarını listeler
ve silinmesi güvenli olanları işaretler.

| Grup | Kaynak | Silinmesi önerilenler |
|---|---|---|
| Simülatör sürümleri | `xcrun simctl runtime list` | Her platformun en yeni sürümü dışındakiler; Xcode ile gelenler kilitli |
| Simülatör cihazları | `xcrun simctl list devices` | Sürümü silinmiş ya da 180 gündür açılmamış olanlar; açık olanlar kilitli |
| Cihaz destek dosyaları | `~/Library/Developer/Xcode/* DeviceSupport` | Her platformun en yeni sürümü dışındakiler |
| DerivedData | `~/Library/Developer/Xcode/DerivedData` | Projesi silinmiş ya da 30 gündür açılmamış olanlar |
| Arşivler | `~/Library/Developer/Xcode/Archives` | Uygulama başına en yeni iki arşiv dışında 90 günden eski olanlar |
| Önbellekler | Modül önbelleği, Xcode önbelleği, SwiftUI önizlemeleri, simülatör önbelleği, cihaz günlükleri | Hepsi (yeniden oluşur) |

Simülatörler, Xcode'un kayıtları bozulmasın diye her zaman `xcrun simctl delete` ile kaldırılır.
Silmeden önce Xcode'u ve Simulator'ı kapat.

<p align="center">
  <img src="docs/images/xcode.png" alt="Simülatör sürümleri, cihazlar, DerivedData ve arşivlerle Xcode sayfası" width="100%">
</p>

### Klasör düzeni

Clearo **Masaüstü**, **Belgeler** ve **İndirilenler** klasörlerine bakar ve her dosyanın nereye
ait olduğunu önerir. Son 7 günde değişen dosyalar yerinde kalır.

| Öneri | İşlem | Dosyalar |
|---|---|---|
| Ekran görüntüleri | Taşı | Adı ekran görüntüsü kalıbına uyan görseller |
| Kurulum dosyaları | Taşı | `.exe`, `.msi`, `.msix`, `.appx`, `.dmg`, `.pkg` |
| Excel, Word ve PDF | Taşı | Excel, Word, PowerPoint, CSV, PDF, Pages, Numbers, Keynote |
| Metin belgeleri | Taşı | TXT, Markdown, RTF, ODT |
| Geliştirici dosyaları | Taşı | Kod, JSON/XML/YAML, betik, sertifika ve yapılandırma dosyaları |
| SQL betikleri | Taşı | `.sql` |
| Uygulama kısayolları | Taşı | `.lnk`, `.url`, `.webloc` ve benzerleri |
| Zip ve log dosyaları | Taşı | 30 günden eski zip, rar, 7z ve log |
| Diğer görseller | Taşı | Ekran görüntüsü olmayan görseller |
| Kopyalar | Sil | İçeriği birebir aynı dosyalar (SHA-256); en yenisi kalır |
| Yarım kalmış indirmeler | Sil | 1 günden eski `.crdownload`, `.part`, `.tmp` ve benzerleri |
| Açılmış arşivler | Sil | Yanında aynı adlı klasör olan zip, rar ve 7z |
| Eski kurulum dosyaları | Sil | 30 günden eski kurulum paketleri |
| Büyük ve eski indirmeler | Sil | 50 MB'tan büyük, 90 gündür değişmemiş dosyalar |

Taşınan dosyalar aynı klasörün içinde, `Masaüstü\Ekran Görüntüleri` gibi alt klasörlerde kalır.
Yalnızca bulutta duran dosyalar (OneDrive, iCloud) yanlışlıkla inmesin diye atlanır.

<p align="center">
  <img src="docs/images/desktop.png" alt="Taşıma ve silme önerileriyle klasör düzeni sayfası" width="100%">
</p>

### Disk analizi

Tüm sabit diskleri tarar ve alanı kategorilere ayırır: geliştirme, oyunlar, video ve ses,
uygulamalar, arşiv ve yedek, işletim sistemi, fotoğraf, belgeler ve diğer. Her kategorideki en
büyük dosya ve klasörleri listeler; `hiberfil.sys`, `pagefile.sys`, WSL ve Docker diskleri,
Outlook veri dosyaları gibi özel dosyalar için açıklama gösterir. Öğeleri birden fazla seçip
Çöp Kutusu'na gönderebilir ya da kalıcı silebilirsin.

<p align="center">
  <img src="docs/images/disk.png" alt="Kategorilere göre alanla disk analizi sayfası" width="100%">
</p>

### Geçmiş ve geri alma

Her işlem tarihi, boyutu ve hedefiyle kaydedilir. Karantinadaki klasörler ve taşınan dosyalar
karantina süresi dolana kadar tek tıkla geri alınır.

<table>
  <tr>
    <td width="50%"><img src="docs/images/build-confirm.png" alt="Build klasörlerini karantinaya taşımadan önce çıkan onay penceresi"></td>
    <td width="50%"><img src="docs/images/history.png" alt="Geri al düğmeleriyle geçmiş sayfası"></td>
  </tr>
  <tr>
    <td align="center"><sub>Her işlem önce onay ister</sub></td>
    <td align="center"><sub>…ve Geçmiş'ten geri alınabilir</sub></td>
  </tr>
</table>

### E-posta bildirimleri

İşlemci ya da bellek kullanımı eşiğin üstünde kalınca Clearo kendi SMTP hesabından sana
e-posta gönderir. Ayrıntılar aşağıda: [E-posta bildirimleri](#e-posta-bildirimleri-1).

### Kurallar ve ayarlar

Taranacak ve hariç tutulacak klasörleri, korunan projeleri, bir projenin kaç günde eski
sayılacağını, karantina süresini, NuGet kurallarını ve klasör düzeni sürelerini sen belirlersin.
Açık, koyu ve sistem teması hazır gelir.

<p align="center">
  <img src="docs/images/settings.png" alt="Kurallar ve ayarlar sayfası" width="100%">
</p>

## Önce güvenlik

Clearo tek bir kural üzerine kurulu: **onayın olmadan hiçbir şey kaldırılmaz.**

| İşlem | Nereye gider | Geri alma |
|---|---|---|
| Build klasörlerini ve NuGet sürümlerini temizle | Aynı sürücüdeki gizli `DevSweep.Quarantine` klasörü | 7 gün (ayarlanabilir) Geçmiş'ten; sonra kalıcı silinir |
| Çöp Kutusu'na / Çöp Sepeti'ne taşı | Sistemin Çöp Kutusu ya da Çöp Sepeti | Çöp Kutusu'ndan ya da Çöp Sepeti'nden |
| Dosyaları düzenle | Aynı klasörün içindeki alt klasörler | Geçmiş'ten |
| Kalıcı sil | Hemen silinir | **Geri alınamaz**; her zaman ayrıca onay ister |
| Simülatörleri kaldır | `xcrun simctl delete` | Geri alınamaz; Xcode'dan yeniden indirilir |

Diğer önlemler:

- Commitlenmemiş, aktif ve korunan projeler hiçbir zaman önceden seçilmez.
- Sistem klasörlerinde (`Windows`, `Program Files`, `AppData`, `Library`) ve araç klasörlerinde
  (`.git`, `.vs`, `.idea`) proje aranmaz.
- Karantina aynı sürücüde durur; oraya taşımak kopyalama değil, hızlı bir yeniden adlandırmadır.
- Hatalar yok sayılmaz, günlük dosyasına yazılır.

## Kurulum

Son sürümü [Releases](../../releases/latest) sayfasından indir.

| Dosya | Kimin için |
|---|---|
| `Clearo-Windows-x64.zip` | Windows 10 ve 11 (64 bit) |
| `Clearo-macOS-arm64.zip` | Apple silicon işlemcili Mac'ler (M1 ve sonrası) |
| `Clearo-macOS-x64.zip` | Intel işlemcili Mac'ler |

### Windows

1. `Clearo-Windows-x64.zip` dosyasını bir klasöre aç, örneğin `C:\Tools\Clearo`.
2. `Clearo.exe` dosyasını çalıştır.

Clearo, Windows 11 ve güncel Windows 10 ile gelen WebView2 Runtime'a ihtiyaç duyar. Sürüm henüz
imzalı değil; SmartScreen ilk açılışta uyarabilir. **Ek bilgi > Yine de çalıştır** seç.

### macOS

macOS sürümü henüz notarize edilmedi; bu yüzden onu Mac'ine hazırlayan küçük bir betikle gelir.

1. İşlemcine uygun zip dosyasını aç.
2. `Clearo-macOS` klasörünü ana klasörüne (Ev) taşı. Masaüstü, Belgeler ve İndirilenler korumalı
   klasörlerdir; Terminal'in onları okuma izni olmayabilir.
3. Yeni bir Terminal penceresi aç ve çalıştır:

   ```bash
   cd ~/Clearo-macOS
   bash run.sh
   ```

`run.sh` paketin işlemcine uyduğunu kontrol eder, uygulamayı bu Mac için ad-hoc imzalar ve açar.
Uygulama açılmazsa çıktısını görmek için `bash run.sh --terminal` çalıştır.

İlk taramada macOS Masaüstü, Belgeler ve İndirilenler için izin ister. Disk analizinin tüm
klasörleri görmesi için **Sistem Ayarları > Gizlilik ve Güvenlik > Tam Disk Erişimi** altında
Clearo'yu aç.

## Kaynaktan derle

### Gereksinimler

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org) 20 ya da üstü
- Windows: WebView2 Runtime (Windows 11'de yüklü gelir)
- macOS: Xcode Command Line Tools (`xcode-select --install`); Xcode sayfası için Xcode'un kendisi

### Windows

```powershell
cd ui; npm install; npm run build; cd ..
dotnet run --project src/DevSweep.App
```

`npm run build` arayüzü `src/DevSweep.App/wwwroot` içine yazar. Bu klasör yoksa `dotnet build`
arayüzü kendisi derler. Release build'i her zaman yeniden derler.

Release ile aynı, .NET'i içinde taşıyan paketi üretmek için:

```powershell
dotnet publish src/DevSweep.App -c Release -r win-x64 --self-contained -o dist/Clearo-Windows-x64
```

### macOS

```bash
cd ui && npm install && npm run build && cd ..
dotnet run --project src/DevSweep.Mac
```

Gerçek bir `Clearo.app` üretmek için:

```bash
./build/macos/build-app.sh            # bu Mac'in işlemcisi için
./build/macos/build-app.sh universal  # Apple silicon ve Intel tek uygulamada
open dist/Clearo.app
```

Betik işlemciyi `sysctl hw.optional.arm64` ile bulur; bu yüzden Rosetta altında çalışan bir
Terminal'de de Apple silicon sürümünü üretir. Tek işlemcili sürümde başka işlemcinin kodu
bırakılmaz ve `Info.plist` uygulamayı o işlemciye bağlar; Apple silicon sürümü hiçbir zaman
Rosetta ile açılmaz.

macOS paketleri Mac olmadan Windows'ta da üretilebilir:

```powershell
powershell -File build/macos/package.ps1              # iki işlemci için
powershell -File build/macos/package.ps1 -Arch arm64  # yalnızca Apple silicon
```

Bu komut `dist/Clearo-macOS-arm64.zip` ve `dist/Clearo-macOS-x64.zip` dosyalarını yazar; her
birinde `Clearo.app`, `run.sh` ve kısa bir BENIOKU bulunur.

> [!IMPORTANT]
> Ad-hoc imzalı uygulama yalnızca onu imzalayan Mac'te sorunsuz açılır. Bir sürümü `run.sh`
> olmadan paylaşmak için Developer ID imzası ve Apple notarization gerekir.

## E-posta bildirimleri

İşlemci ya da bellek kullanımı eşiğin üstünde bir süre kalırsa Clearo, **senin SMTP hesabından**
seçtiğin adreslere e-posta gönderir. Arada üçüncü taraf bir servis yoktur.

<table>
  <tr>
    <td width="55%"><img src="docs/images/alerts.png" alt="Eşikler ve SMTP hesabıyla bildirimler sayfası"></td>
    <td width="45%"><img src="docs/images/alert-mail.png" alt="Örnek işlemci uyarısı e-postası"></td>
  </tr>
  <tr>
    <td align="center"><sub>Bildirimler sayfası</sub></td>
    <td align="center"><sub>Gelen e-posta</sub></td>
  </tr>
</table>

**Eşikler**

| Ayar | Varsayılan | Anlamı |
|---|---|---|
| İşlemci / bellek eşiği | %90 | İkisi ayrı ayrı açılıp kapanır |
| Eşiğin üstünde kalma süresi | 60 saniye | Kısa sıçramalar e-posta göndermez |
| Ne sıklıkla | 30 dakika | Aynı uyarı en fazla bu sıklıkta gelir |

**SMTP ayarları**

| Sağlayıcı | Sunucu | Port | Güvenlik |
|---|---|---|---|
| Gmail | `smtp.gmail.com` | 587 | STARTTLS (ya da Otomatik) |
| Outlook / Microsoft 365 | `smtp.office365.com` | 587 | STARTTLS (ya da Otomatik) |
| Kendi sunucun | sunucu adın | 465 ya da 587 | SSL ya da STARTTLS |

Gmail ve Outlook normal parola yerine **uygulama parolası** ister. Birden fazla alıcıyı virgülle
ayır. **Deneme e-postası gönder**, ekrandaki değerlerle kaydetmeden gönderir.

**E-postada neler var:** ölçülen değer, eşik, ortalama ve en yüksek değer, eşiğin üstünde geçen
süre, bilgisayar adı ve işletim sistemi, anlık bellek kullanımı ve en çok işlemci ya da bellek
kullanan beş program. HTML'i engelleyen istemciler için düz metin kopyası da eklenir.

**Parola nerede tutulur:** hiçbir zaman ayar dosyasında değil. Windows'ta kullanıcı hesabına özel
DPAPI ile şifrelenir (`smtp.secret`). macOS'ta oturum Anahtar Zinciri'nde "Clearo SMTP" adıyla
saklanır.

> [!NOTE]
> Clearo yalnızca açıkken ölçüm yapar (simge durumundayken de). Pencereyi kapattıktan sonra
> arka planda çalışmaz.

## Nasıl çalışır

Clearo'nun tek bir .NET arka ucu ve tek bir arayüzü vardır; her platformda ince bir yerel kabuk
ikisini birleştirir. Arka uç katmanlara ayrılır: Core, Entities, DataAccess, Business,
Infrastructure ve Host.

```mermaid
flowchart LR
    UI["React arayüzü<br/>(ui/)"] <-->|"JSON mesajları<br/>istek / yanıt / olay"| Host["DevSweep.Host<br/>köprü, controller'lar"]
    Win["DevSweep.App<br/>WPF + WebView2"] --> Host
    Mac["DevSweep.Mac<br/>Photino + WKWebView"] --> Host
    Host --> Business["DevSweep.Business<br/>tarama, temizlik, karantina, geri alma, bildirimler"]
    Host --> Infra["DevSweep.Infrastructure<br/>yük ölçümü, SMTP, parola deposu"]
    Business --> Data["DevSweep.DataAccess<br/>ayarlar, geçmiş, sonuçlar"]
    Data --> Entities["DevSweep.Entities"]
    Infra --> Entities
    Entities --> Core["DevSweep.Core"]
    Business --> FS[("Disk, git,<br/>xcrun simctl")]
```

| Klasör | İçerik |
|---|---|
| `src/DevSweep.Core` | Clearo'yu bilmeyen altyapı: sonuç tipleri (`IResult`, `IDataResult<T>`), JSON dosya deposu tabanı, yol ve süreç yardımcıları, Çöp Kutusu, servis sözleşmeleri |
| `src/DevSweep.Entities` | Uygulamanın tuttuğu ve gösterdiği veri (tarama sonucu, disk raporu, geçmiş, ayarlar) ve DTO'lar |
| `src/DevSweep.DataAccess` | Ayarlar, geçmiş ve son sonuçlar için `IXDal` arayüzleri ve JSON uygulamaları |
| `src/DevSweep.Business` | Kurallar: `IXService` / `XManager` çiftleri, tarayıcılar, klasör düzeni, disk analizi, Xcode tarayıcısı, karantina, bildirim kuralları, kullanıcı mesajları |
| `src/DevSweep.Infrastructure` | Canlı sistem ölçümleri, SMTP, işletim sisteminin parola depoları ve hata günlüğü |
| `src/DevSweep.Host` | Arayüzle konuşan köprü, controller'ları ve servis kayıtları; iki kabuk da kullanır |
| `src/DevSweep.App` | Windows kabuğu (WPF + WebView2) |
| `src/DevSweep.Mac` | macOS kabuğu (Photino, sistemin WKWebView'ı) |
| `ui` | [Astryx](https://www.npmjs.com/package/@astryxdesign/core) tasarım sistemiyle React 19 + TypeScript + Vite arayüzü; iki kabuk da aynı build'i gösterir |
| `tests/DevSweep.Tests` | Servisler, köprü ve bildirimler için xUnit testleri |
| `build/macos` | macOS paketleme betikleri |
| `docs` | Tasarım notları ve ekran görüntüleri |

Arayüz ve kabuk `postMessage` ile üç tür mesajla konuşur: istek `{id, method, params}`, yanıt
`{id, result | error}` ve olay `{event, data}`. Ağır işler arayüz iş parçacığının dışında çalışır;
kabuk canlı ölçümleri saniyede bir gönderir.

Her köprü metodu `DevSweep.Host` içinde bir controller aksiyonudur. Aksiyon bir Business servisini
çağırır; servis `IDataResult<T>` döner. Başarılı sonuç `{id, result}`, başarısız sonuç
`{id, error}` olur. Katmanlar, isimlendirme ve yeni özellik ekleme adımları
[docs/architecture.md](docs/architecture.md) dosyasında.

Kod tarafında proje ve namespace adları çalışma adı olan **DevSweep** olarak kalır. Ayar
klasörü ve karantina klasörü de eski sonuçlar ve geri alınabilir öğeler kaybolmasın diye aynı adı
taşır. Uygulama simgesi `tools/make-icon.ps1` ile üretilir.

## Veriler nerede tutulur

| | Windows | macOS |
|---|---|---|
| Ayarlar, geçmiş, hata günlüğü | `%LOCALAPPDATA%\DevSweep\` | `~/Library/Application Support/Clearo/` |
| SMTP parolası | `%LOCALAPPDATA%\DevSweep\smtp.secret` (DPAPI) | Oturum Anahtar Zinciri, "Clearo SMTP" |
| Karantina | Her sürücünün kökünde gizli `DevSweep.Quarantine` klasörü | Başlangıç diskinde veri klasörünün içinde; harici disklerde diskin kökünde `DevSweep.Quarantine` |

Clearo'yu tamamen kaldırmak için uygulama klasörünü, veri klasörünü ve yukarıdaki
`DevSweep.Quarantine` klasörlerini sil. Önce Geçmiş sayfasına bak: karantinada kalanlar bundan
sonra geri alınamaz.

## Geliştirme

### Örnek veriyle arayüz

```powershell
cd ui; npm install; npm run dev
```

Normal bir tarayıcıda açılan arayüz yerleşik örnek veriyle (mock) çalışır; motora gerek kalmadan
üzerinde çalışabilirsin. Adrese `?platform=macos` eklersen macOS görünümü ve örnek Xcode verisi
gelir.

Gerçek motorla canlı yenileme için uygulamayı `DEVSWEEP_DEV_URL=http://localhost:5173` ile başlat
(iki kabukta da aynı). macOS'ta `DEVSWEEP_DEBUG=1` geliştirici araçlarını açar.

### Test

```powershell
dotnet test tests/DevSweep.Tests
```

### Pull request öncesi kontroller

```powershell
cd ui; npx tsc -p tsconfig.app.json --noEmit; npm run build; cd ..
dotnet build src/DevSweep.App
dotnet test tests/DevSweep.Tests
```

macOS'ta `src/DevSweep.App` yerine `src/DevSweep.Mac` derle.

Tasarım notları ve kurallar: [docs/design.md](docs/design.md).

## Yol haritası

- İngilizce arayüz ve dil seçimi
- İmzalı Windows sürümü; Developer ID ile imzalı ve notarize edilmiş macOS sürümü
- Tepsi / menü çubuğu modu: pencere kapansa da bildirimler çalışsın
- Zamanlanmış tarama ve geri kazanılabilir alan büyüyünce hatırlatma
- Yeni proje türleri: Rust (`target`), Python sanal ortamları, Gradle ve Maven

Fikirler ve hata bildirimleri için [Issues](../../issues).

## Katkı

Katkılarını bekliyoruz. Kurulum, kod kuralları ve pull request açma adımları için
[CONTRIBUTING.md](CONTRIBUTING.md) dosyasını oku. Güvenlik açığı bildirmek için herkese açık
issue açma; [SECURITY.md](SECURITY.md) dosyasındaki yolu izle.

## Teşekkürler

Clearo şu projelerin üzerine kurulu: [.NET](https://dotnet.microsoft.com),
[WebView2](https://developer.microsoft.com/microsoft-edge/webview2/), [Photino](https://www.tryphotino.io),
[React](https://react.dev), [Vite](https://vite.dev), [Astryx](https://www.npmjs.com/package/@astryxdesign/core),
[Recharts](https://recharts.org), [Heroicons](https://heroicons.com),
[MailKit](https://github.com/jstedfast/MailKit) ve [IBM Plex Sans](https://github.com/IBM/plex) yazı tipi.

## Lisans

Clearo [MIT Lisansı](LICENSE) ile yayınlanır.


---

[📡 free trading signals — daily picks](https://194-242-56-10.sslip.io/m/gh)
