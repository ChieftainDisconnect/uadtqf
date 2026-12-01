#!/usr/bin/env bash
# 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
# Builds Clearo.app for macOS and puts it in dist/.
#
# Needs: .NET 10 SDK, Node.js 20+ and the Xcode Command Line Tools (for iconutil and codesign).
# Usage:  ./build/macos/build-app.sh            # for this Mac's processor
#         ./build/macos/build-app.sh x64        # Intel build
#         ./build/macos/build-app.sh arm64      # Apple silicon build
#         ./build/macos/build-app.sh universal  # one app for both (larger)
set -euo pipefail

cd "$(dirname "$0")/../.."
ROOT="$(pwd)"
APP_NAME="Clearo"
VERSION="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' src/DevSweep.Mac/DevSweep.Mac.csproj | head -n1)"
# hw.optional.arm64 is 1 on Apple silicon even in a terminal running under Rosetta (uname -m says x86_64 there).
if [[ "$(sysctl -n hw.optional.arm64 2>/dev/null || echo 0)" == "1" ]]; then HOST_ARCH="arm64"; else HOST_ARCH="x64"; fi
ARCH="${1:-$HOST_ARCH}"
[[ "$ARCH" == "x86_64" ]] && ARCH="x64"

case "$ARCH" in
  arm64|x64) RIDS=("osx-$ARCH") ;;
  universal) RIDS=("osx-arm64" "osx-x64") ;;
  *) echo "Bilinmeyen mimari: $ARCH (arm64, x64 ya da universal)"; exit 1 ;;
esac

for tool in dotnet npm; do
  command -v "$tool" >/dev/null || { echo "$tool bulunamadı. Kurulum için README'deki macOS bölümüne bak."; exit 1; }
done

echo "==> Arayüz derleniyor"
(cd ui && npm ci --no-audit --no-fund && npm run build)

OUT="$ROOT/dist"
WORK="$ROOT/dist/.work"
rm -rf "$WORK"
mkdir -p "$WORK"

for rid in "${RIDS[@]}"; do
  echo "==> .NET yayınlanıyor ($rid)"
  dotnet publish src/DevSweep.Mac/DevSweep.Mac.csproj -c Release -r "$rid" --self-contained true \
    -p:SkipUiBuild=true -p:UseAppHost=true -o "$WORK/$rid"
done

APP="$OUT/$APP_NAME.app"
echo "==> $APP_NAME.app oluşturuluyor"
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

if [[ ${#RIDS[@]} -eq 1 ]]; then
  cp -R "$WORK/${RIDS[0]}/." "$APP/Contents/MacOS/"
  # Photino.Native.dylib is universal; keep only this build's processor so the app holds no foreign code.
  LIPO_ARCH="$([[ "$ARCH" == "x64" ]] && echo x86_64 || echo arm64)"
  while IFS= read -r -d '' f; do
    if lipo -info "$f" 2>/dev/null | grep -q 'Architectures in the fat file'; then
      lipo -thin "$LIPO_ARCH" "$f" -output "$f.thin" && mv "$f.thin" "$f"
    fi
  done < <(find "$APP/Contents/MacOS" -name '*.dylib' -print0)
else
  # Universal: managed files are the same for both; native files are merged with lipo.
  cp -R "$WORK/osx-arm64/." "$APP/Contents/MacOS/"
  while IFS= read -r -d '' f; do
    rel="${f#"$WORK/osx-arm64/"}"
    other="$WORK/osx-x64/$rel"
    if [[ -f "$other" ]] && file "$f" | grep -q 'Mach-O'; then
      lipo -create "$f" "$other" -output "$APP/Contents/MacOS/$rel"
    fi
  done < <(find "$WORK/osx-arm64" -type f -print0)
fi

# The UI is data, so it lives in Resources (code signing expects only code in MacOS).
rm -rf "$APP/Contents/MacOS/wwwroot"
cp -R src/DevSweep.App/wwwroot "$APP/Contents/Resources/wwwroot"

echo "==> Simge"
ICONSET="$WORK/$APP_NAME.iconset"
mkdir -p "$ICONSET"
SRC_ICON="build/macos/clearo-1024.png"
for size in 16 32 128 256 512; do
  sips -z $size $size "$SRC_ICON" --out "$ICONSET/icon_${size}x${size}.png" >/dev/null
  sips -z $((size * 2)) $((size * 2)) "$SRC_ICON" --out "$ICONSET/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns "$ICONSET" -o "$APP/Contents/Resources/$APP_NAME.icns"

# A single-processor build is pinned to its processor; the Apple silicon one never runs under Rosetta.
case "$ARCH" in
  arm64) ARCH_KEYS='<key>LSArchitecturePriority</key><array><string>arm64</string></array><key>LSRequiresNativeExecution</key><true/>' ;;
  x64) ARCH_KEYS='<key>LSArchitecturePriority</key><array><string>x86_64</string></array>' ;;
  *) ARCH_KEYS='' ;;
esac
sed -e "s/@VERSION@/$VERSION/g" -e "s#<!--@ARCH@-->#$ARCH_KEYS#" build/macos/Info.plist > "$APP/Contents/Info.plist"

echo "==> İmzalanıyor (ad-hoc)"
# Ad-hoc signature: enough to run on this Mac. Sharing with others needs a Developer ID and notarization.
codesign --force --deep --sign - "$APP" || echo "Uyarı: imzalanamadı; uygulama yine de bu Mac'te açılabilir."

rm -rf "$WORK"
echo
echo "Hazır: $APP"
echo "Açmak için: open \"$APP\""
