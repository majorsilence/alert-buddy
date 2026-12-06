# Packaging and platforms

| Platform | Output | Built by |
|---|---|---|
| Linux x64, arm64 | `.deb`, `.rpm`, `.flatpak` | `packaging/linux/build-{deb,rpm,flatpak}.sh <rid> <version> <outdir>` |
| Windows x64, arm64 | `AlertBuddy-<v>-win-<arch>-setup.exe` (Inno Setup) | `iscc packaging/windows/alertbuddy.iss` (see the script's header for defines) |
| macOS arm64 | `AlertBuddy-<v>-osx-arm64.pkg` | `packaging/macos/build-pkg.sh <version> <outdir>` (on a Mac) |
| Android | `.apk` | `dotnet publish src/AlertBuddy.Android` |
| iPhone, iPad | not released; CI compiles it | `dotnet build src/AlertBuddy.iOS -c Release -r iossimulator-arm64` (on a Mac, `ios` workload) |

All desktop packages are the same `dotnet publish src/AlertBuddy.Desktop -r <rid> --self-contained` output, so the user installs no .NET.
`.github/workflows/release.yml` builds every row on a `v*` tag and attaches them to a draft release.

## What was and was not run

Run on Linux x64: `build-deb.sh`, and the self-contained publish for all five desktop runtimes. **Not run**: the rpm, flatpak, Windows
installer and macOS package scripts (no `rpmbuild`, `flatpak-builder`, Inno Setup or Mac on the author's machine), and the whole
iOS head (it compiles to an empty library off a Mac). Their first CI run is their first test; expect small fixes.

## Signing

* macOS: set `MAC_CERTS_BASE64`, `MAC_CERTS_PASSWORD`, `MAC_APP_IDENTITY`, `MAC_PKG_IDENTITY` (and `MAC_NOTARY_*` to notarise) as repository
  secrets. Without them the pkg is unsigned and Gatekeeper wants right-click > Open.
* Windows installers are unsigned (SmartScreen warns). Add a signing step when there is a certificate.
* iOS needs an Apple developer account and provisioning profile; nothing here signs it.

## iOS head limits

Alerts arrive only while the app is open (PLAN.md 6.3): the head uses `ForegroundOnlyListener`, quiet haptics and quiet notifications.
Sound uses the same cues as the desktop. Local notifications, bedside keep-awake polish and any background refresh are later work.
`Info.plist` allows plain-http loads because a household ntfy server is often on a home network without TLS.
