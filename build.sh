#!/bin/zsh
# ./build.sh          build
# ./build.sh test     run the tests
# ./build.sh list     print the running agents, as the app sees them (add "detailed" for detailed mode)
# ./build.sh pictures redraw the app icon and pictures of every panel state
# ./build.sh install  build and copy to ~/Applications
set -euo pipefail
cd "${0:A:h}"
mkdir -p build

# Command Line Tools can ship an SDK newer than their own compiler, which then can't
# build. The macOS 26 SDK matches Swift 6.2 and 6.3, so prefer it when it's there.
sdks=(/Library/Developer/CommandLineTools/SDKs/MacOSX26*.sdk(Nn))
if (( $#sdks )); then export SDKROOT=$sdks[-1]; fi
flags=(-swift-version 6 -target "$(uname -m)-apple-macosx14.0")
# Other Swift versions may warn about other things, which must not stop anyone from installing.
if [[ "${1:-}" != install ]]; then flags+=(-warnings-as-errors); fi
data=(Sources/{Agent,ChatPeek,ProcessTable,AgentReader,PanelState}.swift)

if [[ "${1:-}" == test ]]; then
    swiftc $flags $data Tests/main.swift -o build/tests
    exec build/tests
fi

if [[ "${1:-}" == list ]]; then
    swiftc $flags -parse-as-library $data Tools/list/list.swift -o build/list
    exec build/list "${@:2}"
fi

if [[ "${1:-}" == pictures ]]; then
    swiftc $flags $data Sources/{BeeView,WorkingDots,PanelView,SettingsView,MenuBarGlyph}.swift Tools/*.swift -o build/pictures
    build/pictures build
    iconutil -c icns build/AppIcon.iconset -o Resources/AppIcon.icns
    exit
fi

app="build/Busy Bees.app"
rm -rf "$app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
swiftc $flags -O -parse-as-library Sources/*.swift -o "$app/Contents/MacOS/BusyBees"
cp Resources/Info.plist "$app/Contents/"
cp Resources/AppIcon.icns "$app/Contents/Resources/"
codesign --force --sign - "$app"

if [[ "${1:-}" == install ]]; then
    if pgrep -x BusyBees >/dev/null; then echo "Quit Busy Bees first."; exit 1; fi
    mkdir -p ~/Applications
    rm -rf ~/"Applications/Busy Bees.app"
    ditto "$app" ~/"Applications/Busy Bees.app"
    echo "Installed in ~/Applications"
fi
