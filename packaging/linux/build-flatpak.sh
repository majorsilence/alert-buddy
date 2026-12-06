#!/usr/bin/env bash
# build-flatpak.sh <linux-x64|linux-arm64> <version> <output dir>  ->  alertbuddy-<version>-<x86_64|aarch64>.flatpak
# Needs flatpak and flatpak-builder, and the org.freedesktop.Platform and Sdk 24.08 runtimes for the machine's own architecture.
set -euo pipefail
rid=${1:?}; version=${2:?}; outdir=${3:?}
here=$(cd "$(dirname "$0")" && pwd); root=$(cd "$here/../.." && pwd)
case "$rid" in linux-x64) arch=x86_64;; linux-arm64) arch=aarch64;; *) echo "unsupported $rid" >&2; exit 1;; esac

work=$(mktemp -d); trap 'rm -rf "$work"' EXIT
mkdir -p "$work/stage" "$outdir"
dotnet publish "$root/src/AlertBuddy.Desktop" -c Release -r "$rid" --self-contained -o "$work/stage/app"
cp "$here/com.majorsilence.alertbuddy.desktop" "$work/stage/"
cp "$root/src/AlertBuddy.Desktop/Assets/icon-256.png" "$work/stage/"
sed -e "s/@VERSION@/$version/" -e "s/@DATE@/$(date -u +%F)/" "$here/com.majorsilence.alertbuddy.metainfo.xml" > "$work/stage/com.majorsilence.alertbuddy.metainfo.xml"
cp "$here/flatpak/com.majorsilence.alertbuddy.yml" "$work/"

cd "$work"
flatpak-builder --arch="$arch" --force-clean --disable-rofiles-fuse --repo=repo build com.majorsilence.alertbuddy.yml
flatpak build-bundle --arch="$arch" repo "$outdir/alertbuddy-${version}-${arch}.flatpak" com.majorsilence.alertbuddy
