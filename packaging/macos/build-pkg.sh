#!/usr/bin/env bash
# build-pkg.sh <version> <output dir>  ->  AlertBuddy-<version>-osx-arm64.pkg   (run on macOS: needs iconutil, pkgbuild, codesign)
# Optional signing, all from the environment (never from the repo):
#   MAC_APP_IDENTITY   "Developer ID Application: ..."   signs the .app with the hardened runtime
#   MAC_PKG_IDENTITY   "Developer ID Installer: ..."      signs the .pkg
# Without them the package is unsigned: Gatekeeper asks for a right-click > Open the first time. Notarisation is a separate step
# (xcrun notarytool submit), done by the release workflow when its secrets exist.
set -euo pipefail
version=${1:?}; outdir=${2:?}
here=$(cd "$(dirname "$0")" && pwd); root=$(cd "$here/../.." && pwd)

work=$(mktemp -d); trap 'rm -rf "$work"' EXIT
app="$work/Alert Buddy.app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources" "$outdir"
dotnet publish "$root/src/AlertBuddy.Desktop" -c Release -r osx-arm64 --self-contained -o "$app/Contents/MacOS"
chmod 755 "$app/Contents/MacOS/AlertBuddy"
sed "s/@VERSION@/$version/g" "$here/Info.plist.in" > "$app/Contents/Info.plist"

iconset="$work/AlertBuddy.iconset"; mkdir "$iconset"
src="$root/assets/icon/icon-1024.png"
for s in 16 32 128 256 512; do
  sips -z $s $s "$src" --out "$iconset/icon_${s}x${s}.png" >/dev/null
  sips -z $((s*2)) $((s*2)) "$src" --out "$iconset/icon_${s}x${s}@2x.png" >/dev/null
done
iconutil -c icns "$iconset" -o "$app/Contents/Resources/AlertBuddy.icns"

if [ -n "${MAC_APP_IDENTITY:-}" ]; then
  # Every native library inside the bundle must be signed before the bundle is, or the signature is refused.
  find "$app/Contents/MacOS" -type f \( -name '*.dylib' -o -name '*.so' \) -exec codesign --force --timestamp --options runtime --sign "$MAC_APP_IDENTITY" {} \;
  codesign --force --timestamp --options runtime --entitlements "$here/entitlements.plist" --sign "$MAC_APP_IDENTITY" "$app/Contents/MacOS/AlertBuddy"
  codesign --force --timestamp --options runtime --entitlements "$here/entitlements.plist" --sign "$MAC_APP_IDENTITY" "$app"
fi

sign=()
[ -n "${MAC_PKG_IDENTITY:-}" ] && sign=(--sign "$MAC_PKG_IDENTITY")
pkgbuild --component "$app" --install-location /Applications "${sign[@]}" "$outdir/AlertBuddy-${version}-osx-arm64.pkg"
