# How to use Busy Bees

Busy Bees is a little bee in your Mac's menu bar, or near the clock on Windows. It shows which Claude agents are working, and which one needs you. An agent is one Claude chat that can do work for you.

**Do you have a Windows PC? Go to [On Windows](#on-windows).** The steps below are for a Mac.

You don't need Terminal. Let Claude install it for you, or go through steps 1 to 3 once yourself.

- [Let Claude do it](#let-claude-do-it)
- [What you need](#what-you-need)
- [1. Download](#1-download)
- [2. Open it the first time](#2-open-it-the-first-time)
- [3. Take the tour and check it works](#3-take-the-tour-and-check-it-works)
- [Every day](#every-day)
- [If something goes wrong](#if-something-goes-wrong)
- [Get a newer version](#get-a-newer-version)
- [Build it yourself](#build-it-yourself)
- [Remove it](#remove-it)
- [On Windows](#on-windows)

<p align="center">
  <img src="docs/tutorial.webp" width="720" alt="A 30-second animation of installing Busy Bees on a Mac. The steps below say the same in words.">
</p>

## Let Claude do it

Two ways to install: let Claude do it, or follow the steps below yourself. Both end the same.

1. Open Claude Code on the computer you want the app on. In the Claude app, that's the **Code** tab. In a terminal, type `claude`.
2. Copy this whole message, paste it in, and send it.

```text
Install Busy Bees on this computer for me. It's a free app that shows which Claude agents are working: https://github.com/KitoCodes/busy-bees
I'm new to this, so use short, simple words.

1. Check if this is a Mac with macOS 14 or later, or a PC with Windows 10 or 11. If it's neither, stop and tell me.
2. Read https://raw.githubusercontent.com/KitoCodes/busy-bees/main/TUTORIAL.md so you know the steps for my computer.
3. Tell me in one or two lines what you are about to do, and wait for my OK.
4. Download the app only from https://github.com/KitoCodes/busy-bees/releases/latest (Busy-Bees.dmg for a Mac, Busy-Bees.exe for Windows). If the file for my computer isn't there, stop and tell me.
5. Put it where the tutorial says. If a copy is already on this computer, ask me before you replace it.
6. Open it. If my computer stops it, don't work around that. Show me what to press, as the tutorial explains.
7. Check that it's running. Then tell me what I should see, how to use it, and how to remove it.

Don't use administrator rights, change security settings, or install anything else. If a step fails, stop and tell me what you saw.
```

Claude tells you its plan and waits for your OK. You still press **Open Anyway** and type your Mac's password yourself. Never give Claude your password.

## What you need

- **A Mac with macOS 14 or later.** To check, open the Apple menu in the top left corner and choose **About This Mac**. Apple silicon and Intel Macs both work.
- **Your Mac's password.** You type it once, when you open the app the first time.
- **Claude Code on this Mac.** That is the part of Claude that Busy Bees watches. In the Claude app, it is the **Code** tab. If you use `claude` in a terminal, that works too.

## 1. Download

1. Press **[Download Busy Bees for Mac](https://github.com/KitoCodes/busy-bees/releases/latest/download/Busy-Bees.dmg)**.

   **You should see** a file called `Busy-Bees.dmg`, usually in your Downloads folder.

2. Open that file.

   **You should see** a window that says "Drag the bee into Applications". The bee is on the left and the **Applications** folder is on the right.

3. Drag the bee onto the **Applications** folder.

   **You should see** Busy Bees when you open your Applications folder.

## 2. Open it the first time

Open **Busy Bees** from your Applications folder. Don't open it from the download's window.

Your Mac will say "Busy Bees" was not opened. That's normal, and you only do this once for each version you download.

<table align="center">
  <tr>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/open-1-dark.png"><img src="docs/open-1-light.png" width="250" alt="The message that Busy Bees was not opened, with Done marked"></picture></td>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/open-2-dark.png"><img src="docs/open-2-light.png" width="250" alt="Privacy and Security in System Settings, with Open Anyway marked"></picture></td>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/open-3-dark.png"><img src="docs/open-3-light.png" width="250" alt="The last question, with Open Anyway marked"></picture></td>
  </tr>
  <tr>
    <td align="center"><b>1.</b> Press <b>Done</b>.</td>
    <td align="center"><b>2.</b> Press <b>Open Anyway</b>.</td>
    <td align="center"><b>3.</b> Press it once more.</td>
  </tr>
</table>

1. In the message, press **Done**. Don't press Move to Trash.

   **You should see** the message go away. Busy Bees isn't open yet.

2. Open the Apple menu, then **System Settings**, then **Privacy & Security**. Scroll down to **Security**.

   **You should see** a line saying that "Busy Bees" was blocked, with an **Open Anyway** button. The button stays for about an hour after you tried to open the app.

3. Press **Open Anyway**. Your Mac asks once more, so press **Open Anyway** again and enter your Mac's password.

   **You should see** a window called **Welcome**, with a happy bee.

On macOS 14 it's shorter: in Applications, hold Control, click **Busy Bees**, choose **Open**, then press **Open** again.

### Why does my Mac say this?

Your Mac didn't find anything bad. It says this about every app that Apple hasn't checked. Apple only checks apps from makers who pay for its developer program, and this is a free hobby project.

You don't have to take my word for it. All the code is [on GitHub](https://github.com/KitoCodes/busy-bees), and GitHub builds the download from it, [in the open](https://github.com/KitoCodes/busy-bees/actions/workflows/release.yml). You can also [build it yourself](#build-it-yourself).

Only press **Open Anyway** for an app you trust, and leave your Mac's protection switched on.

## 3. Take the tour and check it works

### Take the tour

The welcome has four short pages. Press **Continue** to go on. On the last page, press **Show My Agents**.

The last page has a switch for **Detailed mode**. You can leave it off and choose later.

**You should see** two things:

- A window called **Busy Bees**, with a big bee in it.
- A small bee in the menu bar, near the clock.

You can close the window. The bee stays in the menu bar. Click it to see the same list again.

### Check it works

Give Claude a small job and watch the bee.

1. Open the Claude app and go to the **Code** tab. Start a new chat that runs on this Mac. Choose **Local**, not **Cloud**, and pick any folder.
2. Ask for something that takes a little while. For example:

   > Write a long story about a bee who learns to fly. Don't make any files.

3. While Claude is writing, click the bee in the menu bar.

   **You should see**, within a few seconds:

   - a happy bee, and the words "1 agent is working"
   - a row for your chat, which may be called "Untitled chat" at first, with three dots in a yellow circle
   - the number **1** beside the bee in the menu bar

4. Wait until Claude is done.

   **You should see** a napping bee and the words "Nobody is working". The number is gone. Your chat is now listed as resting.

If other Claude chats are open too, they are counted as well, so your number can be higher.

That's it. Busy Bees works.

## Every day

You don't have to do anything. Look at the bee when you wonder how Claude is doing.

### The bee's face

Click the bee in the menu bar to see its face.

| The bee | What it means |
| --- | --- |
| **Napping** | Nobody is working. |
| **Happy** | Your agents are working. You can do something else. |
| **Worried, with an exclamation mark** | An agent needs you. |
| **Worried, with a question mark** | The bee can't see your agents right now. It keeps trying. |

### The menu bar

| Beside or above the small bee | What it means |
| --- | --- |
| **A number** | How many agents are working. |
| **No number** | Nobody is working, or you turned the number off. |
| **An exclamation mark** | An agent needs you. |

Busy Bees doesn't make a sound or send a notification when an agent needs you. The exclamation mark is the sign to look for.

### The list

Each row is one agent. The ones that need you come first. [What you see](README.md#what-you-see) explains every kind of row.

**To open a chat, click its row.** If the chat is in the Claude app, that chat opens. If it's in a terminal, the terminal app comes to the front, and you pick the tab yourself.

**To clear a row, press its x.** A row that needs you always shows the x. For a resting row, point at it first. A row that is working has no x.

Clearing only tidies the list. Your chat isn't touched, and a question you clear still waits for your answer. The row comes back when something new happens in that chat, or when you open Busy Bees again.

### Useful settings

Click the bee, then the gear.

- **Open when I log in:** the bee is there every time you start your Mac. It's off until you turn it on.
- **Show the window when it opens:** turn this off if you only want the bee in the menu bar.
- **Hide resting chats after:** how long a finished chat stays in the list. It starts at 1 hour.
- **Detailed mode:** shows what you asked and the last three steps of each busy agent. [Read what it looks at](README.md#detailed-mode) before you turn it on.
- **Theme:** changes the colour of the bee.

### Close it or quit it

Closing the window leaves the bee in the menu bar. To stop Busy Bees, click the bee and press **Quit**. Your Claude chats keep going.

## If something goes wrong

| What you see | What to do |
| --- | --- |
| "Busy Bees" was not opened | This is normal the first time. Follow [step 2](#2-open-it-the-first-time). |
| There is no **Open Anyway** button | It goes away after about an hour. Open Busy Bees from Applications again, press **Done**, and look again. |
| "Move Busy Bees to Applications first" | You opened it from the download's window. Press **OK**, drag the bee onto the Applications folder, and open it from there. |
| "Another Busy Bees is already open" | You have two copies. Press **Show the Other One** to find the other copy. Click the bee and press **Quit**, move that copy to the Trash, then open the one you want. Your settings stay. |
| No bee in the menu bar | A full menu bar can hide it. Click **Busy Bees** in the Dock, and the window opens. |
| A bee, but no number | Nobody is working, or **Show the number in the menu bar** is off in Settings. |
| "No agents are running", but Claude is busy | Check that the chat is in the **Code** tab, or is `claude` in a terminal. Check that it runs on this Mac. Chats in the cloud are not shown. |
| A finished chat is gone from the list | It rested for an hour, or you cleared it. It's still open in Claude. To keep chats longer, change **Hide resting chats after**. |
| "I can't see your agents" | Busy Bees couldn't read Claude's list. It tries again every few seconds. |
| "I can't tell" on a row | Busy Bees doesn't know what that agent is doing. Open the chat in Claude to look. If every row says it, a Claude update may have changed something. [Get a newer version](#get-a-newer-version), if there is one. |
| "Has a menu open" on a row | A menu is open in that terminal. Close it there, or press the **x**. After an hour it counts as resting. |
| A beep when you click a row | Busy Bees couldn't find the app that runs that agent. Go to it yourself. |
| "Allow Busy Bees in System Settings" under **Open when I log in** | Open **System Settings**, then **General**, then **Login Items**, and allow Busy Bees. |

Still stuck? [Tell me what happened](https://github.com/KitoCodes/busy-bees/issues). Pictures of the list can show your chat titles, so hide anything private first.

## Get a newer version

Busy Bees never goes online, so it can't tell you about a new version. You can look at [the newest one](https://github.com/KitoCodes/busy-bees/releases/latest) yourself.

1. Click the bee and press **Quit**.
2. [Download it again](https://github.com/KitoCodes/busy-bees/releases/latest/download/Busy-Bees.dmg) and open the file.
3. Drag the bee onto the **Applications** folder and choose **Replace**.
4. Open Busy Bees. Your Mac stops the new version once too, so follow [step 2](#2-open-it-the-first-time) again.

**You should see** the bee back in the menu bar. Your settings stay, and the tour doesn't come again.

If you once built it yourself, the old copy is in the Applications folder inside your home folder. Quit it and move it to the Trash, so you don't end up with two.

## Build it yourself

Most people can skip this part. It uses Terminal.

You need Apple's Command Line Tools with Swift 6. If you have the downloaded Busy Bees, quit it and move it to the Trash first.

Get the code:

```bash
git clone https://github.com/KitoCodes/busy-bees.git
```

Go into its folder:

```bash
cd busy-bees
```

Build it and put it in place:

```bash
./build.sh install
```

**You should see** "Installed in ~/Applications". That is the Applications folder inside your home folder.

Open **Busy Bees** from there. Your Mac doesn't stop an app you built yourself.

## Remove it

The steps are in the README, under [Remove it](README.md#remove-it).

## On Windows

> [!NOTE]
> The Windows version is new. It was tested on GitHub's Windows machines, not yet on people's own PCs.

You need Windows 10 (version 1903 or later) or Windows 11, and Claude Code on this PC. That is the **Code** tab in the Claude app, or `claude` in a terminal.

### Download it on Windows

1. Press **[Download Busy Bees for Windows](https://github.com/KitoCodes/busy-bees/releases/latest/download/Busy-Bees.exe)**. If your browser says the file isn't often downloaded, choose to keep it.

   **You should see** a file called `Busy-Bees.exe`, usually in your Downloads folder.

2. Move it to a folder where it can stay, such as **Documents**. That file is the whole app, so don't delete it.

### Open it the first time on Windows

1. Double-click `Busy-Bees.exe`.

   **You may see** a blue window that says **Windows protected your PC**.

2. Press **More info**. Then press **Run anyway**.

   **You should see** a window called **Welcome**, with a happy bee.

3. Take the short tour. On the last page, press **Show My Agents**.

   **You should see** a window called **Busy Bees**. You can close it. The bee stays near the clock.

**Why does Windows say this?** Windows didn't find anything bad. It says this about apps it doesn't know yet from makers it can't name. A certificate that names the maker costs money, and this is a free hobby project. All the code is [on GitHub](https://github.com/KitoCodes/busy-bees), and GitHub builds the download from it, [in the open](https://github.com/KitoCodes/busy-bees/actions/workflows/release.yml). Only press **Run anyway** for an app you trust.

If there is no **Run anyway** button, your PC may be managed by a school or company, or have Smart App Control on. Then Busy Bees can't run there. Please don't switch off your PC's protection for it.

### Find the small bee

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/windows-near-the-clock-dark.png"><img src="docs/windows-near-the-clock-light.png" width="420" alt="The page of the tour that shows the small bee near the clock"></picture>
</p>

Windows often hides new icons. Click the small arrow near the clock. If the bee is there, drag it onto the taskbar, so you can always see it.

### Check it works on Windows

1. Ask Claude for something that takes a little while. For example:

   > Write a long story about a bee who learns to fly. Don't make any files.

2. While Claude is writing, click the small bee.

   **You should see**, within a few seconds, a happy bee, the words "1 agent is working" and a row for your chat. The small bee has the number **1**.

3. Wait until Claude is done.

   **You should see** a napping bee and the words "Nobody is working".

If other Claude chats are working too, they are counted as well.

### Every day on Windows

- **Look at the small bee.** A number is how many agents are working. More than nine shows as **9+**. A red exclamation mark means an agent needs you. There is no sound and no notification.
- **Click the small bee** to see the list. Click somewhere else, or press Escape, to close it. The [bee's face](#the-bees-face) means the same as on a Mac.
- **Click a row** to open that chat. For an agent in a terminal, its window comes to the front. If the terminal has several tabs, pick the tab yourself.
- **Press the x** on a row to clear it. Your chat isn't touched.
- **Press the gear** for settings. **Open when I log in** opens the bee every time you start your PC. It's off until you turn it on.
- **To stop Busy Bees,** right-click the small bee and choose **Quit**.

### If something goes wrong on Windows

| What you see | What to do |
| --- | --- |
| No bee near the clock | Click the small arrow near the clock. Or open `Busy-Bees.exe` again, and its window opens. |
| "Windows can't open this chat for me" | Windows knows no app for Claude's links. Open the Claude app and pick the chat there. |
| "I can't find this agent's window" | Go to that agent yourself. Some agents have no window. |
| "Another Busy Bees is already open" | You have two copies. Quit the open one, then open the one you want. You can delete the other. |
| "Windows has it switched off" under **Open when I log in** | Open Windows **Settings**, then **Apps**, then **Startup**, and turn on Busy Bees. |
| "No agents are running", but Claude is busy | Check that Claude runs on this PC. Chats in the cloud and Claude Code inside Linux (WSL) are not shown. |
| "I can't tell" on a row | Open the chat in Claude to look. If every row says it, a Claude update may have changed something. |
| "I couldn't save your settings" | Busy Bees can't write to its folder in `%APPDATA%`. Your choice works until you quit. |

### Get a newer version on Windows

1. Right-click the small bee and choose **Quit**. Windows can't replace the file while the app is open.
2. [Download it again](https://github.com/KitoCodes/busy-bees/releases/latest/download/Busy-Bees.exe) and put it in place of the old file.
3. Open it. Windows may ask once more.

Your settings stay.

To remove Busy Bees, follow [the steps in the README](README.md#remove-it).
