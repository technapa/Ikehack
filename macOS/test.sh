#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
mode=${1:-Release}
app=${2:-"$PWD/bin/macOS/$mode/Ikehack.app"}
bin="$app/Contents/MacOS/Ikehack"
engine="$app/Contents/Resources/Engine/IkehackEngine"
codesign --verify --strict "$app"
test "$(lipo -archs "$bin")" = arm64
test "$(lipo -archs "$engine")" = arm64
mkdir -p artifacts
out=$(mktemp -d "$PWD/artifacts/check.XXXXXX")
echo "$out"
"$bin" --self-test "$out/gui" -ApplePersistenceIgnoreState YES
"$bin" --self-test "$out/relaunch" --check-previous -ApplePersistenceIgnoreState YES
"$bin" --self-test "$out/erased" --check-erased -ApplePersistenceIgnoreState YES
mkdir "$out/catalog"
"$engine" --test-export "$out/catalog"
python3 macOS/verify.py "$out" "$engine"
node tests/workshop.cjs
node tests/voice.cjs
