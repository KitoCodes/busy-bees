<p align="center">
  <img src="docs/banner.png" width="820" alt="Busy Bees. See which Claude agents are working, and which one needs you.">
</p>

<p align="center">
  A little bee that keeps an eye on your Claude agents.<br>
  It lives in your Mac's menu bar, or near the clock on Windows.
</p>

<p align="center">
  <a href="https://github.com/KitoCodes/busy-bees/actions/workflows/test.yml"><img src="https://github.com/KitoCodes/busy-bees/actions/workflows/test.yml/badge.svg" alt="Tests"></a>
</p>

<p align="center">
  <a href="#install">Install</a> &nbsp;·&nbsp;
  <a href="TUTORIAL.md">Tutorial</a> &nbsp;·&nbsp;
  <a href="#what-you-see">What you see</a> &nbsp;·&nbsp;
  <a href="#detailed-mode">Detailed mode</a> &nbsp;·&nbsp;
  <a href="#good-to-know">Good to know</a> &nbsp;·&nbsp;
  <a href="#how-it-knows">How it knows</a>
</p>

<table align="center">
  <tr>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/empty-dark.png"><img src="docs/empty-light.png" width="250" alt="A napping bee: no agents are running"></picture></td>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/working-dark.png"><img src="docs/working-light.png" width="250" alt="A happy bee: two agents are working"></picture></td>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/needs-you-dark.png"><img src="docs/needs-you-light.png" width="250" alt="A worried bee: one agent needs you"></picture></td>
  </tr>
  <tr>
    <td align="center"><b>Napping.</b> Nobody is working.</td>
    <td align="center"><b>Happy.</b> Agents are working.</td>
    <td align="center"><b>Worried.</b> An agent needs you.</td>
  </tr>
</table>

## Install

<p align="center">
  <a href="https://github.com/KitoCodes/busy-bees/releases/latest/download/Busy-Bees.dmg"><b>Download Busy Bees for Mac</b></a>
  &nbsp;·&nbsp;
  <a href="https://github.com/KitoCodes/busy-bees/releases/latest/download/Busy-Bees.exe"><b>Download Busy Bees for Windows</b></a>
</p>

### On a Mac

It works on macOS 14 or later, on Apple silicon and Intel Macs.

1. Open the file you downloaded.
2. Drag the bee onto the **Applications** folder.
3. Open **Busy Bees** from Applications.

#### The first time you open it

Your Mac stops Busy Bees, and that is expected.

**[Let Claude install it for you](TUTORIAL.md#let-claude-do-it)**, or [see what to press, with pictures](TUTORIAL.md#2-open-it-the-first-time). [The full tutorial](TUTORIAL.md) also covers everyday use, problems, newer versions and building it yourself.

### On Windows

It works on Windows 10 (version 1903 or later) and Windows 11. There is nothing to install.

1. Put the file you downloaded, `Busy-Bees.exe`, in a folder where it can stay, such as Documents.
2. Open it.
3. Windows may say **Windows protected your PC**. Press **More info**, then **Run anyway**. It says this because I don't pay for a certificate that tells Windows who made the app.

[The Windows tutorial](TUTORIAL.md#on-windows) goes through it step by step.

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/windows-needs-you-dark.png"><img src="docs/windows-needs-you-light.png" width="300" alt="The Windows version: a worried bee, one agent that needs you and two that are working"></picture>
</p>

> [!NOTE]
> The Windows version is new. It was tested on GitHub's Windows machines, not yet on people's own PCs. If something is wrong, [tell me](https://github.com/KitoCodes/busy-bees/issues).

## What you see

In the menu bar, or near the clock on Windows, the number by the bee is how many agents are working. An exclamation mark means one needs you.

| In the list | What it means |
| --- | --- |
| **Red** | The agent asked you something. These come first. |
| **Yellow** | The agent is working. Its helpers are listed under it. Another theme changes this colour. |
| **Grey box with a prompt** | It stopped talking but left a command running. It isn't counted as working. |
| **Question mark** | Busy Bees can't tell, so it says so. |
| **Resting** | Open chats waiting for your next message. Click the line to show or hide them. After an hour they leave the list, but stay open in Claude. |

Click a Claude app chat to open it. Click a terminal agent to bring the terminal app forward, then pick the tab yourself.

**To clear a row**, press the **x** on it. Rows that don't need you show it when you point at them. The chat itself isn't touched, and a question you clear still waits for your answer. The row comes back when something new happens in that chat, or when you open Busy Bees again.

## Detailed mode

Want to see what your agents are doing? Press the gear and turn on **Detailed mode**. Every agent that is working or needs you then shows what you asked and its last three steps.

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/detailed-dark.png"><img src="docs/detailed-light.png" width="380" alt="Two agents in detailed mode, each with your question and its newest steps"></picture>
</p>

It is off until you turn it on, because Busy Bees has to read the end of those chats. It shows short descriptions, never the commands themselves. Nothing is saved, and nothing leaves your computer.

## Settings

- **Theme:** Honey, Mint, Sky, Lavender or Rose.
- **Appearance:** light, dark, or the same as your computer.
- **Hide resting chats after:** 1 hour, 4 hours, 1 day, or never.
- **Show the number:** on or off.

Settings can also open Busy Bees when you log in, keep its window closed at the start, and show the welcome again.

## Good to know

> [!NOTE]
> Busy Bees only looks. It never changes Claude's files, and it opens your chats only in detailed mode.

- It checks every 3 seconds.
- A menu left open in a terminal isn't a question. After an hour, Busy Bees counts that chat as resting.
- Chats in the cloud are not shown. On Windows, neither is Claude Code inside Linux (WSL).
- "Finished but not read yet" is not shown. Only the Claude app knows that.
- After Busy Bees starts, an agent that was already working may show too short a time.
- A helper you stop by hand may stay listed until its chat finishes the turn.

## How it knows

Claude Code keeps one small file per running session in `~/.claude/sessions`, on Windows in `.claude\sessions` in your user folder. Busy Bees reads the name, folder, state and time from it, and checks that the process is still alive. The official `claude agents --json` command shows the same states, but not the link to the chat or the time.

> [!IMPORTANT]
> These files are not a documented promise, so a Claude update could change them. If that happens, agents show as "I can't tell".

To compare the two lists on a Mac:

```bash
./build.sh list
```

```bash
claude agents --json
```

## For developers

```bash
./build.sh test
```

```bash
./build.sh pictures
```

The first runs the tests. The second redraws the banner and every screen into `build/`, with made-up names, and replaces the app icon and the download's background in `Resources/`.

To build the download yourself, run `./build.sh dmg`. The Windows version is in the `windows` folder. [CONTRIBUTING.md](CONTRIBUTING.md) explains how to build that, and how to make a release.

## Remove it

On a Mac:

1. Turn off **Open when I log in** in Settings, and quit the app.
2. Move **Busy Bees** from Applications to the Trash.
3. To forget its settings too, run:

```bash
defaults delete ge.kito.busy-bees
```

On Windows:

1. Turn off **Open when I log in** in Settings, and quit the app.
2. Delete `Busy-Bees.exe`.
3. To forget its settings too, delete the folder `Busy Bees` in `%APPDATA%`. You can paste `%APPDATA%` into the address bar of a folder window.

## Help out

Ideas and fixes are welcome. Start with [CONTRIBUTING.md](CONTRIBUTING.md). For security problems, see [SECURITY.md](SECURITY.md).

This is a hobby project. It is not made or supported by Anthropic. The code is free to use under the [MIT licence](LICENSE).
