#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
DIST="$ROOT/dist"
NAME="sc_not_commadrid"
VERSION="${1:-1.0.0}"

rm -rf "$DIST"
mkdir -p "$DIST"

# Source zip (all)
(cd "$ROOT" && zip -r "$DIST/${NAME}-${VERSION}-source.zip" . \
  -x '*/bin/*' '*/obj/*' '*/.git/*' '*/dist/*' '*/.gradle/*' '*/build/*' '*/.DS_Store' '*/__pycache__/*')

# Windows/.NET package (source + build instructions; also publish if possible)
mkdir -p "$DIST/windows-dotnet"
cp -r "$ROOT/windows-dotnet" "$DIST/windows-dotnet/"
cp "$ROOT/README.md" "$ROOT/LICENSE" "$DIST/windows-dotnet/"
(cd "$DIST/windows-dotnet" && zip -r "$DIST/${NAME}-${VERSION}-windows-dotnet.zip" .)

# macOS Python package
mkdir -p "$DIST/mac"
cp -r "$ROOT/mac" "$DIST/mac/"
cp "$ROOT/README.md" "$ROOT/LICENSE" "$DIST/mac/"
(cd "$DIST/mac" && zip -r "$DIST/${NAME}-${VERSION}-mac.zip" .)

# iOS source package
mkdir -p "$DIST/ios"
cp -r "$ROOT/ios" "$DIST/ios/"
cp "$ROOT/README.md" "$ROOT/LICENSE" "$DIST/ios/"
(cd "$DIST/ios" && zip -r "$DIST/${NAME}-${VERSION}-ios.zip" .)

# Android source package
mkdir -p "$DIST/android"
cp -r "$ROOT/android" "$DIST/android/"
cp "$ROOT/README.md" "$ROOT/LICENSE" "$DIST/android/"
(cd "$DIST/android" && zip -r "$DIST/${NAME}-${VERSION}-android.zip" .)

# Publish dotnet self-contained for Windows if runtime available (best-effort)
if command -v dotnet >/dev/null 2>&1; then
  echo "Attempting dotnet publish for win-x64 (best-effort)..."
  if dotnet publish "$ROOT/windows-dotnet/ComunidadMadridNotificaciones.csproj" -c Release -r win-x64 --self-contained false -o "$DIST/win-x64" >/tmp/dotnet_publish.log 2>&1; then
    (cd "$DIST/win-x64" && zip -r "$DIST/${NAME}-${VERSION}-win-x64-dotnet.zip" .)
    echo "win-x64 publish packaged."
  else
    echo "win-x64 publish skipped (see /tmp/dotnet_publish.log)."
  fi
fi

# Platform tarballs (common on mac/linux)
(cd "$DIST" && tar -czf "${NAME}-${VERSION}-mac.tar.gz" -C mac .)
(cd "$DIST" && tar -czf "${NAME}-${VERSION}-windows-dotnet.tar.gz" -C windows-dotnet .)
(cd "$DIST" && tar -czf "${NAME}-${VERSION}-android.tar.gz" -C android .)
(cd "$DIST" && tar -czf "${NAME}-${VERSION}-ios.tar.gz" -C ios .)

# checksums
(cd "$DIST" && sha256sum *.zip *.tar.gz > SHA256SUMS.txt)

echo "Packages created in $DIST:"
ls -lh "$DIST"/*.zip "$DIST"/SHA256SUMS.txt
