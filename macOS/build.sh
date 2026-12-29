#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
mode=${1:-Release}
case "$mode" in
    Debug) id=be.technapa.ikehack.debug; flags=(-D DEBUG -g) ;;
    Release) id=be.technapa.ikehack.mac; flags=(-O) ;;
    *) echo "Usage: macOS/build.sh [Debug|Release]" >&2; exit 2 ;;
esac
export DOTNET_CLI_TELEMETRY_OPTOUT=1
if [[ -x artifacts/sdk/dotnet ]]; then export PATH="$PWD/artifacts/sdk:$PATH"; fi
out="$PWD/bin/macOS/$mode"
mkdir -p "$out"
stage=$(mktemp -d "$out/build.XXXXXX")
trap 'if [[ "$stage" == "$out"/build.?????? && ! -e "$stage/previous.app" ]]; then rm -rf -- "$stage"; fi' EXIT
app="$stage/Ikehack.app"
resources="$app/Contents/Resources"
engine="$resources/Engine"
mkdir -p "$app/Contents/MacOS" "$resources"
swiftc -swift-version 6 -target arm64-apple-macos14.0 "${flags[@]}" macOS/*.swift -o "$app/Contents/MacOS/Ikehack"
engineFlags=(-p:UseAppHost=true)
if [[ "$mode" == Release ]]; then engineFlags+=(-p:DebugType=None -p:DebugSymbols=false); fi
dotnet publish macOS/Engine/Engine.csproj "${engineFlags[@]}" -c "$mode" -r osx-arm64 --self-contained -o "$engine"
cp -R Assets LICENSE THIRD-PARTY-NOTICES.md licenses "$resources/"
sdk=$(dotnet --list-sdks | awk '/^10\./ {print}' | tail -1 | sed 's/.*\[//;s|/sdk\]$||')
cp "$sdk/LICENSE.txt" "$sdk/ThirdPartyNotices.txt" "$engine/"
sed -i '' -e 's|C:\\App\\Ikehack\\Exports|~/Ikehack/Exports|g' -e "s|l'Explorateur Windows|le Finder|g" "$resources/Assets/index.html"
# Match the printable area of the Mac A4 driver and keep the cutting list with its diagram.
cat >> "$resources/Assets/workshop.css" <<'CSS'
@media print {
    #wk-print { font-family: -apple-system, sans-serif }
    #wk-print .wk-map { height: 108mm }
    #wk-print :is(td,th) { padding: 1.25mm }
}
CSS
icon="$stage/Ikehack.iconset"
mkdir "$icon"
for n in 16 32 128 256 512; do
    sips -z "$n" "$n" Assets/icon.png --out "$icon/icon_${n}x${n}.png" >/dev/null
    sips -z "$((n*2))" "$((n*2))" Assets/icon.png --out "$icon/icon_${n}x${n}@2x.png" >/dev/null
done
iconutil -c icns "$icon" -o "$resources/Ikehack.icns"
version=$(sed -n 's|.*<Version>\(.*\)</Version>.*|\1|p' Ikehack.csproj)
cat > "$app/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<plist version="1.0"><dict>
<key>CFBundleExecutable</key><string>Ikehack</string>
<key>CFBundleName</key><string>Ikehack</string>
<key>CFBundleIconFile</key><string>Ikehack.icns</string>
<key>CFBundleIdentifier</key><string>$id</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleDevelopmentRegion</key><string>fr</string>
<key>CFBundleShortVersionString</key><string>$version</string>
<key>CFBundleVersion</key><string>$version</string>
<key>LSMinimumSystemVersion</key><string>14.0</string>
<key>NSHighResolutionCapable</key><true/>
</dict></plist>
PLIST
codesign --force -s - "$engine/IkehackEngine" "$engine"/*.dylib
codesign --force -s - "$app"
codesign --verify --strict "$app"
if [[ -d "$out/Ikehack.app" ]]; then mv "$out/Ikehack.app" "$stage/previous.app"; fi
if ! mv "$app" "$out/"; then
    if [[ -d "$stage/previous.app" ]]; then mv "$stage/previous.app" "$out/Ikehack.app"; fi
    exit 1
fi
if [[ -d "$stage/previous.app" ]]; then mv "$stage/previous.app" "$stage/replaced"; fi
echo "$out/Ikehack.app"
