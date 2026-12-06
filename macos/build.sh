#!/bin/bash
set -euo pipefail

# Takes the Windows export root (motions/ and audio/) and a destination directory.
if [[ $# -ne 2 && $# -ne 3 ]]; then
    echo "Usage: $0 <asset directory> <output directory> [libwebp source for Catalina]" >&2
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
binary="$app/Contents/MacOS/QueenPet"
archive="憎恶女王桌宠1.0_macOS.zip"
if [[ $# -eq 3 ]]; then
    webp=$(cd "$3" && pwd)
    archive="憎恶女王桌宠1.0_macOS_10.15.7_Intel.zip"
    plutil -replace LSMinimumSystemVersion -string 10.15 "$app/Contents/Info.plist"
    cmake -S "$webp" -B "$work/webp" -DCMAKE_BUILD_TYPE=Release \
        -DCMAKE_OSX_ARCHITECTURES=x86_64 -DCMAKE_OSX_DEPLOYMENT_TARGET=10.15 \
        -DBUILD_SHARED_LIBS=OFF -DWEBP_BUILD_EXTRAS=OFF
    cmake --build "$work/webp" --target webpdemux webpdecoder --parallel 3
    cp "$webp/COPYING" "$resources/libwebp-COPYING.txt"
    cp "$webp/PATENTS" "$resources/libwebp-PATENTS.txt"
    xcrun swiftc -swift-version 5 -O -target x86_64-apple-macos10.15 -D CATALINA \
        -import-objc-header "$webp/src/webp/demux.h" "$here"/*.swift \
        "$work/webp/libwebpdemux.a" "$work/webp/libwebpdecoder.a" -o "$binary"
    xcrun lipo "$binary" -verify_arch x86_64
    xcrun vtool -show-build "$binary" | grep -Eq 'minos 10\.15(\.0)?$'
else
    for arch in arm64 x86_64; do
        xcrun swiftc -swift-version 5 -O -target "$arch-apple-macos11.0" \
            "$here"/*.swift -o "$work/QueenPet-$arch"
    done
    xcrun lipo -create "$work/QueenPet-arm64" "$work/QueenPet-x86_64" -output "$binary"
    xcrun lipo "$binary" -verify_arch arm64 x86_64
fi
plutil -lint "$app/Contents/Info.plist"
codesign --force --sign - "$app"
codesign --verify --strict --verbose=2 "$app"
ditto -c -k --keepParent "$app" "$work/QueenPet.zip"
mv -f "$work/QueenPet.zip" "$out/$archive"
