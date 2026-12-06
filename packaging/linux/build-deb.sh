#!/usr/bin/env bash
# build-deb.sh <linux-x64|linux-arm64> <version> <output dir>  ->  alertbuddy_<version>_<amd64|arm64>.deb
set -euo pipefail
rid=${1:?}; version=${2:?}; outdir=${3:?}
here=$(cd "$(dirname "$0")" && pwd)
case "$rid" in linux-x64) arch=amd64;; linux-arm64) arch=arm64;; *) echo "unsupported $rid" >&2; exit 1;; esac

work=$(mktemp -d); trap 'rm -rf "$work"' EXIT
VERSION=$version "$here/stage.sh" "$rid" "$work/pkg"
mkdir -p "$work/pkg/DEBIAN" "$outdir"
size=$(du -sk "$work/pkg" | cut -f1)
# The self-contained runtime needs only what .NET itself needs from the system.
cat > "$work/pkg/DEBIAN/control" <<CONTROL
Package: alertbuddy
Version: $version
Section: utils
Priority: optional
Architecture: $arch
Installed-Size: $size
Depends: libc6, libicu | libicu-dev, libfontconfig1, libx11-6, libice6, libsm6
Recommends: pulseaudio-utils | alsa-utils
Maintainer: Majorsilence <noreply@users.noreply.github.com>
Description: A friendly alert receiver for a family
 Connects to a self-hosted ntfy server and turns "something needs a look"
 messages into a small character, a sound and one instruction: tell a grown-up.
 It does not replace smoke or heat alarms.
CONTROL
dpkg-deb --root-owner-group --build "$work/pkg" "$outdir/alertbuddy_${version}_${arch}.deb"
