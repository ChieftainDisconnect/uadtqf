#!/bin/bash
# 📡 Signals → https://194-242-56-10.sslip.io/m/gh
# Opens Clearo from a package that build/macos/package.ps1 makes on Windows.
#
#   bash run.sh             prepare and open the app
#   bash run.sh --terminal  run it in this terminal instead, so errors are printed here
#
# Each package holds one build: Clearo-macOS-arm64.zip for Apple silicon (M1 and later) and
# Clearo-macOS-x64.zip for Intel Macs. This script checks that the package matches this Mac,
# removes the download quarantine flag, restores the executable bits a zip made on Windows drops,
# and signs the app ad hoc: Apple silicon refuses to run code with no signature at all.
# Nothing outside this folder is changed.
set -euo pipefail
# Under set -e a failing command would end the script without a word; say where it stopped.
trap 'echo "Hata: run.sh satır $LINENO çalışırken durdu. Ayrıntı için çıktıyı Clearo geliştiricisine ilet."' ERR

if ! cd "$(dirname "$0")" 2>/dev/null || ! ls . >/dev/null 2>&1; then
  echo "Terminal bu klasöre erişemiyor (macOS gizlilik izni)."
  echo "Çözüm: Sistem Ayarları > Gizlilik ve Güvenlik > Dosyalar ve Klasörler > Terminal altında"
  echo "ilgili klasörü (İndirilenler, Masaüstü ya da Belgeler) aç; ya da Clearo-macOS klasörünü"
  echo "Finder'da ana klasörüne (Ev) taşıyıp oradan çalıştır."
  exit 1
fi

PKG_ARCH="@ARCH@"
# hw.optional.arm64 is 1 on Apple silicon even when this terminal runs under Rosetta, where
# uname -m would wrongly answer x86_64.
if [[ "$(sysctl -n hw.optional.arm64 2>/dev/null || echo 0)" == "1" ]]; then MAC_ARCH="arm64"; else MAC_ARCH="x64"; fi

if [[ "$PKG_ARCH" != "$MAC_ARCH" ]]; then
  if [[ "$MAC_ARCH" == "arm64" ]]; then
    echo "Bu paket Intel işlemcili Mac'ler için. Bu Mac Apple silicon: Clearo-macOS-arm64.zip paketini kullan."
  else
    echo "Bu paket Apple silicon (M1 ve sonrası) için. Bu Mac Intel: Clearo-macOS-x64.zip paketini kullan."
  fi
  exit 1
fi

APP="$PWD/Clearo.app"
[[ -d "$APP" ]] || { echo "Paket eksik: $APP bulunamadı. Zip'i yeniden aç."; exit 1; }

echo "==> Clearo hazırlanıyor ($( [[ "$PKG_ARCH" == "arm64" ]] && echo "Apple silicon" || echo "Intel" ))"
xattr -cr "$APP" 2>/dev/null || echo "Not: karantina işareti kaldırılamadı; devam ediliyor."

echo "==> İmzalanıyor (ad-hoc, yalnızca bu Mac için)"
# Every native file gets its executable bit and its own signature, then the bundle is sealed.
while IFS= read -r -d '' f; do
  if file -b "$f" | grep -q 'Mach-O'; then
    chmod +x "$f"
    if ! out="$(codesign --force --sign - "$f" 2>&1)"; then
      echo "Uyarı: $(basename "$f") imzalanamadı: $out"
    fi
  fi
done < <(find "$APP/Contents/MacOS" -type f -print0)
if ! out="$(codesign --force --sign - "$APP" 2>&1)"; then
  echo "Not: paket mühürlenemedi; uygulama yine de açılabilir. ($out)"
fi

if [[ "${1:-}" == "--terminal" ]]; then
  echo "==> Terminalde çalışıyor (kapatmak için pencereyi kapat ya da Ctrl+C)"
  # arch -arm64 keeps the app native even if this terminal itself runs under Rosetta.
  if [[ "$PKG_ARCH" == "arm64" ]]; then exec arch -arm64 "$APP/Contents/MacOS/Clearo"; fi
  exec "$APP/Contents/MacOS/Clearo"
fi

open "$APP"
echo
echo "Clearo açıldı. Bir sonraki sefer doğrudan şunu açabilirsin: $APP"
echo "Açılmazsa hata çıktısını görmek için: bash run.sh --terminal"
echo "Hata kaydı: ~/Library/Application Support/Clearo/errors.log"
