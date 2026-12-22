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

The first runs the tests. The second prints your own agents as the app sees them. The third draws every state of the panel into `build/`, so look at them in light and dark. It also redraws `Resources/AppIcon.icns`, so only commit that file if you meant to change the icon.

## Before you open a pull request

- Keep it to one change, and say why it helps.
- Add a test when you change how something works.
- Use made-up names in tests and pictures, never your own chats.
- Use everyday words in the app.

## Promises to keep

- Busy Bees only reads. It never changes Claude's files.
- It opens chats only in detailed mode, and never shows the commands inside them.
- Nothing leaves the Mac.
- Nothing moves while the panel is out of sight.
- When it can't tell, it says so. It never guesses.
