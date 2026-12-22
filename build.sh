#!/bin/zsh
# ./build.sh          build
# ./build.sh test     run the tests
# ./build.sh list     print the running agents, as the app sees them (add "detailed" for detailed mode)
# ./build.sh pictures redraw the app icon, the download's background and pictures of every screen
# ./build.sh install  build and copy to ~/Applications
# ./build.sh dmg      build the download, for Apple silicon and Intel Macs
# ./build.sh window   arrange the download's window again, after changing Tools/disk-image.applescript
#
# The version number is in the VERSION file, and nowhere else.
#
# With an Apple Developer ID, "dmg" can also sign and notarize. Set these first:
#   SIGN_IDENTITY   the certificate's name, "Developer ID Application: ..."
#   NOTARY_KEY      path to an App Store Connect API key (.p8)
#   NOTARY_KEY_ID, NOTARY_ISSUER   that key's ID and issuer
set -euo pipefail
cd "${0:A:h}"
mkdir -p build

# Command Line Tools can ship an SDK newer than their own compiler, which then can't
# build. The macOS 26 SDK matches Swift 6.2 and 6.3, so prefer it when it's there.
sdks=(/Library/Developer/CommandLineTools/SDKs/MacOSX26*.sdk(Nn))
if (( $#sdks )); then export SDKROOT=$sdks[-1]; fi
target() { print -r -- "$1-apple-macosx14.0"; }
flags=(-swift-version 6)
# Other Swift versions may warn about other things, which must not stop anyone from installing.
if [[ "${1:-}" != install ]]; then flags+=(-warnings-as-errors); fi
native=(-target "$(target "$(uname -m)")")
data=(Sources/{Agent,ChatPeek,ProcessTable,AgentReader,PanelState,ClearedRows}.swift)

name="Busy Bees"
binary=BusyBees
app="build/$name.app"

if [[ "${1:-}" == test ]]; then
    swiftc $flags $native $data Sources/FirstOpen.swift Tests/main.swift -o build/tests
    exec build/tests
fi

if [[ "${1:-}" == list ]]; then
    swiftc $flags $native -parse-as-library $data Tools/list/list.swift -o build/list
    exec build/list "${@:2}"
fi

if [[ "${1:-}" == pictures ]]; then
    swiftc $flags $native $data Sources/{BeeView,Theme,WorkingDots,PanelView,SettingsView,WelcomeFrame,WelcomeView,MenuBarGlyph}.swift Tools/*.swift -o build/pictures
    build/pictures build
    iconutil -c icns build/AppIcon.iconset -o Resources/AppIcon.icns
    tiffutil -cathidpicheck build/disk-image@1x.png build/disk-image@2x.png -out Resources/disk-image/background.tiff
    exit
fi

# build_app ARCHITECTURE...
build_app() {
    local version arch job jobs=() parts=() sign=(--force --sign "${SIGN_IDENTITY:--}")
    version=$(<VERSION)
    rm -rf "$app"
    mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
    for arch in "$@"; do
        swiftc $flags -target "$(target $arch)" -O -parse-as-library Sources/*.swift -o "build/$binary-$arch" & jobs+=($!)
        parts+=("build/$binary-$arch")
    done
    for job in $jobs; do wait $job; done
    lipo -create $parts -output "$app/Contents/MacOS/$binary"
    cp Resources/Info.plist "$app/Contents/"
    plutil -insert CFBundleShortVersionString -string "$version" "$app/Contents/Info.plist"
    plutil -insert CFBundleVersion -string "$version" "$app/Contents/Info.plist"
    cp Resources/AppIcon.icns "$app/Contents/Resources/"
    # Notarization needs the hardened runtime and Apple's time stamp.
    if [[ -n "${SIGN_IDENTITY:-}" ]]; then sign+=(--options runtime --timestamp); fi
    codesign $sign "$app"
}

# Everything on the disk image, except how its window looks.
fill_disk_image() {
    rm -rf build/disk-image
    mkdir -p build/disk-image/.background
    ditto "$app" "build/disk-image/$name.app"
    ln -s /Applications build/disk-image/Applications
    cp Resources/disk-image/background.tiff build/disk-image/.background/
}

if [[ "${1:-}" == window ]]; then
    if [[ -e "/Volumes/$name" ]]; then echo "Eject the $name disk first."; exit 1; fi
    build_app "$(uname -m)"
    fill_disk_image
    # Finder writes down where the disk image was, so keep it out of your home folder.
    place=$(mktemp -d /tmp/disk-image.XXXXXX)
    hdiutil create -quiet -volname "$name" -srcfolder build/disk-image -fs HFS+ -format UDRW "$place/window.dmg"
    hdiutil attach -quiet -noautoopen "$place/window.dmg"
    trap 'hdiutil detach -quiet "/Volumes/$name"; rm -rf "$place"' EXIT
    osascript Tools/disk-image.applescript "$name" "$name.app"
    sync
    cp "/Volumes/$name/.DS_Store" Resources/disk-image/window
    exit
fi

if [[ "${1:-}" == dmg ]]; then
    image="build/${name// /-}.dmg"
    build_app arm64 x86_64
    fill_disk_image
    cp Resources/disk-image/window build/disk-image/.DS_Store
    hdiutil create -quiet -ov -volname "$name" -srcfolder build/disk-image -fs HFS+ -format UDZO "$image"
    if [[ -n "${SIGN_IDENTITY:-}" ]]; then codesign --sign "$SIGN_IDENTITY" --timestamp "$image"; fi
    if [[ -n "${NOTARY_KEY:-}" ]]; then
        xcrun notarytool submit "$image" --key "$NOTARY_KEY" --key-id "$NOTARY_KEY_ID" --issuer "$NOTARY_ISSUER" --wait
        xcrun stapler staple "$image"
    fi
    echo "Made $image, version $(<VERSION)"
    exit
fi

if [[ "${1:-}" == install ]]; then
    if pgrep -x $binary >/dev/null; then echo "Quit $name first."; exit 1; fi
    if [[ -e "/Applications/$name.app" ]]; then
        echo "The downloaded $name is in Applications. Move it to the Trash first, so you don't end up with two."
        exit 1
    fi
fi

build_app "$(uname -m)"

if [[ "${1:-}" == install ]]; then
    mkdir -p ~/Applications
    rm -rf ~/"Applications/$name.app"
    ditto "$app" ~/"Applications/$name.app"
    echo "Installed in ~/Applications"
fi
