# DevSweep: tasarım

## Amaç

Geliştirici makinesinde biriken yeniden üretilebilir dosyaları (build çıktıları, `node_modules`,
kullanılmayan NuGet sürümleri) bulmak ve masaüstündeki dağınıklık için gruplama önerisi vermek.
Önce kişisel araç; ileride Microsoft Store.

Görsel tasarım: Claude Design canvas "DevSweep – masaüstü temizlik uygulaması tasarımı"
(6 ekran: Genel Bakış, Build artıkları, Paket önbellekleri, Masaüstü düzeni, Geçmiş & geri al,
Kurallar & ayarlar).

## Hedefler

- Diski tarayıp proje köklerini ve yeniden üretilebilir klasörlerini boyutlarıyla listelemek.
- NuGet global önbelleğinde hiçbir projenin kullanmadığı sürümleri bulmak.
- Masaüstü dosyaları için kurallı taşıma önerileri ve içerik bazlı kopya tespiti.
- Her işlemin geri alınabilmesi.

## Hedef dışı (şimdilik)

- `.csproj` içindeki kullanılmayan `PackageReference` analizi (Roslyn). Sonraki faz.
- Tepsi, zamanlanmış tarama, masaüstünü canlı izleme. Sonraki faz.
- IDE'de açık proje tespiti. Sonraki faz; şimdilik "son aktivite" ve git durumu kullanılır.

## Anti-hedefler

- Kullanıcı onayı olmadan hiçbir şeyi silmemek ya da taşımamak.
- Geri alınamayan kalıcı silme yapmamak (karantina süresi dolana kadar).

## Yaklaşım seçimi

| Seçenek | Artı | Eksi |
|---|---|---|
| A) WPF / WinUI 3 native | Tek dil, tek süreç | Tasarım XAML'e elle çevrilir, Astryx kullanılamaz |
| **B) WPF kabuk + WebView2 + React/Astryx, .NET motor** (seçildi) | Tasarım Astryx ile birebir, motor hızlı C#, küçük kurulum, MSIX uyumlu | İki dil, tipli köprü sözleşmesi gerekir |
| C) Electron + React/Astryx | Tamamen web yığını | Ağır (150 MB+), Node ile tarama yavaş |

Kullanıcı B'yi seçti, kabuk WPF.

## Mimari

```
DevSweep.slnx
src/DevSweep.Core            altyapı: Results, JSON depo tabanı, yardımcılar, servis sözleşmeleri
src/DevSweep.Entities        Concrete varlıklar ve DTO'lar
src/DevSweep.DataAccess      IXDal / JsonXDal: ayarlar, geçmiş, son sonuçlar
src/DevSweep.Business        IXService / XManager, tarayıcılar, karantina, Messages
src/DevSweep.Infrastructure  yük ölçümü, SMTP, parola deposu, hata günlüğü
src/DevSweep.Host            köprü, controller'lar, servis kayıtları
src/DevSweep.App       net10.0-windows WPF: pencere, WebView2, köprü
tests/DevSweep.Tests          xUnit

Katmanların ayrıntısı: [architecture.md](architecture.md).
ui/                    Vite + React 19 + TypeScript + Astryx (theme-neutral)
```

- UI build çıktısı `src/DevSweep.App/wwwroot` içine gider; WebView2 bunu
  `https://app.devsweep/` sanal host adıyla sunar. İnternet gerekmez.
- Geliştirmede `DEVSWEEP_DEV_URL=http://localhost:5173` verilirse WebView2 Vite dev server'ı açar.
- UI tarayıcıda tek başına açılırsa sahte köprü (mock) devreye girer.

## Köprü sözleşmesi

JS → C#: `{ id, method, params }`. C# → JS: `{ id, result }` ya da `{ id, error }`.
Olaylar: `{ event, data }` (ör. `scanProgress`).

Metotlar: `getState`, `scan`, `cleanArtifacts(ids)`, `cleanPackages(ids)`,
`applyDesktop(suggestionIds)`, `getHistory`, `undo(operationId)`, `getSettings`,
`saveSettings(settings)`, `openFolder(id)`.

Güvenlik: UI hiçbir zaman dosya yolu göndermez; yalnızca son taramanın ürettiği kimlikleri
gönderir. Motor yolu kendi önbelleğinden bulur ve tarama köklerinin içinde olduğunu doğrular.

## Silme modeli: karantina

- Seçilen klasör/dosya aynı sürücüdeki `X:\DevSweep.Quarantine\<işlem-id>\` altına **taşınır**
  (aynı birimde yeniden adlandırma; anında, kopyalamasız).
- Geri al: öğeler eski yerine taşınır. Hedef doluysa o öğe atlanır ve raporlanır.
- Karantina süresi (varsayılan 7 gün) dolan işlemler uygulama açılışında kalıcı silinir.
- Geri Dönüşüm Kutusu kullanılmadı: büyük öğelerde Windows sessizce kalıcı silebiliyor.

## Kurallar

- Proje kökü: `*.csproj|*.fsproj|*.vbproj` (.NET), `package.json` (Node/Angular),
  `pubspec.yaml` (Flutter).
- Silinebilir klasörler: .NET `bin`, `obj`; Node `node_modules`, `dist`, `.angular`;
  Flutter `build`, `.dart_tool`. Yalnızca ilgili proje dosyasının yanındaysa.
- Son aktivite: git deposu varsa `.git/logs/HEAD` son kaydı, yoksa proje kökündeki kaynak
  dosyalarının en yeni değişiklik zamanı.
- Durum: commitlenmemiş değişiklik varsa `Dirty`; son aktivite eşikten (30 gün) eskiyse `Stale`;
  değilse `Active`. Varsayılan seçim: `Stale` ve `Dirty` değil.
- NuGet: `NUGET_PACKAGES` ya da `%USERPROFILE%\.nuget\packages`. Kullanım, bulunan projelerin
  `obj/project.assets.json` dosyalarından okunur. Her paketin en yeni sürümü ve son 14 günde
  inen sürümler korunur.
- Masaüstü: ekran görüntüleri, kurulum dosyaları, SQL, ofis belgeleri, eski arşiv/log,
  diğer görseller; kısayollar ve son 7 günde değişen dosyalar yerinde kalır. Kopyalar
  boyut + SHA-256 ile bulunur, en yenisi kalır, diğerleri karantinaya gider.

## Veri

`%LOCALAPPDATA%\DevSweep\settings.json` ve `history.json`.

## Builder'a kalanlar

Tepsi, zamanlayıcı, canlı izleme, Roslyn analizi, MSIX paketleme, karanlık tema.


---

📡 Signals: [free trading signals — daily picks](https://194-242-56-10.sslip.io/m/gh)
