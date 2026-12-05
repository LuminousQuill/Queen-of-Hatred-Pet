#!/bin/bash
set -euo pipefail

# Takes the Windows export root (motions/ and audio/) and a destination directory.
if [[ $# -ne 2 ]]; then
    echo "Usage: $0 <Windows asset directory> <output directory>" >&2
    exit 2
fi
assets=$(cd "$1" && pwd)
out=$2
here=$(cd "$(dirname "$0")" && pwd)
repo=$(cd "$here/.." && pwd)
mkdir -p "$out"
out=$(cd "$out" && pwd)
work=$(mktemp -d)
trap 'rm -rf -- "$work"' EXIT

app="$work/憎恶女王桌宠.app"
resources="$app/Contents/Resources"
mkdir -p "$app/Contents/MacOS" "$resources/motions" "$resources/audio"
shopt -s nullglob
motions=("$assets"/motions/*.webp)
audio=("$assets"/audio/*.wav)
if [[ ! -s "$assets/motions/motions.json" ]] || (( ${#motions[@]} == 0 || ${#audio[@]} == 0 )); then
    echo 'The Windows export must include the motion manifest, animated WebP files, and WAV tracks.' >&2
    exit 1
fi
cp "$assets/motions/motions.json" "${motions[@]}" "$resources/motions/"
cp "${audio[@]}" "$resources/audio/"
cp "$repo/animations/02-skeleton/art/wand.png" "$repo/desktop/ego-wand.png" \
    "$repo/desktop/love-hate-seals.png" "$repo/NOTICE.txt" "$repo/LICENSE" "$resources/"
cp "$here/Info.plist" "$app/Contents/"
plutil -lint "$app/Contents/Info.plist"

for arch in arm64 x86_64; do
    xcrun swiftc -swift-version 5 -O -target "$arch-apple-macos11.0" \
        "$here"/*.swift -o "$work/QueenPet-$arch"
done
binary="$app/Contents/MacOS/QueenPet"
xcrun lipo -create "$work/QueenPet-arm64" "$work/QueenPet-x86_64" -output "$binary"
xcrun lipo -verify_arch arm64 x86_64 "$binary"
codesign --force --sign - "$app"
codesign --verify --strict --verbose=2 "$app"
ditto -c -k --keepParent "$app" "$work/QueenPet.zip"
mv -f "$work/QueenPet.zip" "$out/憎恶女王桌宠1.0_macOS.zip"
