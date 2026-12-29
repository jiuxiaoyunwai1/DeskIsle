#!/bin/zsh
set -euo pipefail
cd "${0:A:h}"

configuration=${1:-release}
swift build -c "$configuration"
bin=$(swift build -c "$configuration" --show-bin-path)
assets="$PWD/.build/art"
stage="$PWD/.build/桌屿.app"
mkdir -p "$assets" "$stage/Contents/MacOS" "$stage/Contents/Resources/zh-Hans.lproj"
swift Scripts/DrawAssets.swift "$assets"
iconutil -c icns "$assets/AppIcon.iconset" -o "$stage/Contents/Resources/AppIcon.icns"
cp "$assets/Lake.jpg" "$stage/Contents/Resources/"
cp Bundle/Info.plist "$stage/Contents/"
cp "$bin/DeskIsle" "$stage/Contents/MacOS/DeskIsle.next"
mv -f "$stage/Contents/MacOS/DeskIsle.next" "$stage/Contents/MacOS/DeskIsle"
codesign --force --sign - "$stage"
codesign --verify --strict "$stage"
if [[ "$configuration" == release ]]; then
  ditto "$stage" "$PWD/桌屿.app"
  echo "已生成 $PWD/桌屿.app"
fi
