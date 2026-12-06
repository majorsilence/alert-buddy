#!/usr/bin/env bash
# Publishes the desktop head self-contained for one Linux runtime and lays out the install tree the deb and rpm both ship:
#   stage.sh <linux-x64|linux-arm64> <out dir>
# The tree is rooted like the target filesystem: opt/alertbuddy (the program), usr/bin/alertbuddy (a link), usr/share (desktop file, icon).
set -euo pipefail
rid=${1:?runtime identifier, linux-x64 or linux-arm64}
out=${2:?output directory}
root=$(cd "$(dirname "$0")/../.." && pwd)

rm -rf "$out"
mkdir -p "$out/opt/alertbuddy" "$out/usr/bin" "$out/usr/share/applications" "$out/usr/share/icons/hicolor/256x256/apps" "$out/usr/share/metainfo"
dotnet publish "$root/src/AlertBuddy.Desktop" -c Release -r "$rid" --self-contained -o "$out/opt/alertbuddy"
chmod 755 "$out/opt/alertbuddy/AlertBuddy"
ln -s ../../opt/alertbuddy/AlertBuddy "$out/usr/bin/alertbuddy"
cp "$root/packaging/linux/com.majorsilence.alertbuddy.desktop" "$out/usr/share/applications/"
cp "$root/src/AlertBuddy.Desktop/Assets/icon-256.png" "$out/usr/share/icons/hicolor/256x256/apps/com.majorsilence.alertbuddy.png"
sed -e "s/@VERSION@/${VERSION:-0.0.0}/" -e "s/@DATE@/$(date -u +%F)/" \
    "$root/packaging/linux/com.majorsilence.alertbuddy.metainfo.xml" > "$out/usr/share/metainfo/com.majorsilence.alertbuddy.metainfo.xml"

# Packages must not inherit the build user's umask.
find "$out" -type d -exec chmod 755 {} +
find "$out" -type f ! -perm /111 -exec chmod 644 {} +
