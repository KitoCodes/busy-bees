# Helping out

Ideas, bug reports and fixes are welcome.

## Try your change

You need macOS 14 or later and Apple's Command Line Tools with Swift 6. There is no Xcode project and nothing else to download.

```bash
./build.sh test
```

```bash
./build.sh list
```

```bash
./build.sh pictures
```

The first runs the tests. The second prints your own agents as the app sees them. The third draws every screen into `build/`, so look at them in light and dark. It also redraws `Resources/AppIcon.icns` and the download's background in `Resources/disk-image`, so only commit those if you meant to change them.

## The Windows version

It is in the `windows` folder: `Core` has the logic, `App` the screens and the parts that ask Windows, and `Tests` the tests. It does what the Mac version does, so change both when you can. You need Windows and the .NET SDK, version 8 or later. The app itself needs nothing extra on Windows 10 and 11.

Run the tests:

```bash
dotnet run --project windows/Tests -c Release
```

Build the app, as `windows/App/bin/Release/net48/Busy-Bees.exe`:

```bash
dotnet build windows/App -c Release
```

Print your own agents as the app sees them. Add `detailed` for detailed mode:

```bash
windows/App/bin/Release/net48/Busy-Bees.exe --list | more
```

Draw every screen into `build/pictures`:

```bash
windows/App/bin/Release/net48/Busy-Bees.exe --pictures build/pictures
```

No PC? GitHub does all of this for every pull request. Look at **windows-pictures** at the bottom of the run's page. It also has pictures of the real app on a real screen, and runs the real Claude Code against a pretend server.

## Before you open a pull request

- Keep it to one change, and say why it helps.
- Add a test when you change how something works.
- Use made-up names in tests and pictures, never your own chats.
- Use everyday words in the app.

## Promises to keep

- Busy Bees only reads. It never changes Claude's files.
- It opens chats only in detailed mode, and never shows the commands inside them.
- Nothing leaves the computer.
- Nothing moves while the panel is out of sight.
- When it can't tell, it says so. It never guesses.

## Make a release

The version number is in the `VERSION` file, and nowhere else.

1. Change `VERSION`, for example to `1.1.0`, and merge that into `main`.
2. Tag that commit `v1.1.0` and push the tag. GitHub runs the tests, builds the Mac and the Windows download and puts both in one **draft** release.
3. Download the draft's files, open them and try the app. Then press **Publish release**.

To build the same file on your Mac, as `build/Busy-Bees.dmg`:

```bash
./build.sh dmg
```

After changing where the icons sit in the download's window, in `Tools/disk-image.applescript`:

```bash
./build.sh window
```

The Windows download is not signed, so Windows warns about it. Signing needs a paid certificate.

### Signing the Mac version, if you have a paid Apple Developer account

Without it everything works, but people have to press **Open Anyway** once. With it, macOS opens the app without stopping. Add these secrets to the repository, and the release workflow signs and notarizes by itself. Then also take the note about the first time out of `Tools/DiskImage.swift`, the README and the tutorial, because the message is gone:

| Secret | What it is |
| --- | --- |
| `SIGN_IDENTITY` | The certificate's name, starting with "Developer ID Application:" |
| `SIGN_CERTIFICATE` | The certificate and its key as a `.p12` file, written as base64 |
| `SIGN_CERTIFICATE_PASSWORD` | The password of that `.p12` file |
| `NOTARY_KEY` | The text of an App Store Connect API key (`.p8`) |
| `NOTARY_KEY_ID` and `NOTARY_ISSUER` | That key's ID and issuer |

Never tell people to turn off macOS's checks to get around the message.
