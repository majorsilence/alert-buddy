#!/usr/bin/env bash
# build-rpm.sh <linux-x64|linux-arm64> <version> <output dir>  ->  alertbuddy-<version>-1.<x86_64|aarch64>.rpm   (needs rpmbuild)
set -euo pipefail
rid=${1:?}; version=${2:?}; outdir=${3:?}
here=$(cd "$(dirname "$0")" && pwd)
case "$rid" in linux-x64) arch=x86_64;; linux-arm64) arch=aarch64;; *) echo "unsupported $rid" >&2; exit 1;; esac

work=$(mktemp -d); trap 'rm -rf "$work"' EXIT
VERSION=$version "$here/stage.sh" "$rid" "$work/stage"
mkdir -p "$outdir"
rpmbuild -bb --target "$arch" --define "_topdir $work/rpm" --define "_stage $work/stage" --define "ab_version $version" "$here/alertbuddy.spec"
cp "$work/rpm/RPMS/$arch/"*.rpm "$outdir/"
