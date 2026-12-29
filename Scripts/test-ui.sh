#!/bin/zsh
set -euo pipefail
cd "${0:A:h:h}"
./构建.command debug
cd .build
rm -f check-widgets.json
trap 'rm -f check-widgets.json launched.txt' EXIT
mkdir -p LaunchProbe.app/Contents/MacOS
swiftc ../Scripts/LaunchProbe.swift -o LaunchProbe.app/Contents/MacOS/LaunchProbe
cat > LaunchProbe.app/Contents/Info.plist <<'EOF'
<?xml version="1.0" encoding="UTF-8"?>
<plist version="1.0"><dict>
<key>CFBundleIdentifier</key><string>local.deskisle.launch-probe</string>
<key>CFBundleName</key><string>LaunchProbe</string>
<key>CFBundleExecutable</key><string>LaunchProbe</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>LSUIElement</key><true/>
</dict></plist>
EOF
codesign --sign - --force LaunchProbe.app
./桌屿.app/Contents/MacOS/DeskIsle --check-ui
