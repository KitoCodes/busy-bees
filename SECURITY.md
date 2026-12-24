# Security

Found a way to misuse Busy Bees? Please don't open a public issue. Use **Report a vulnerability** on the repository's **Security** tab.

What it reads, all on your own computer (on Windows, `~` is your user folder):

- `~/.claude/sessions`: one small status file for each running agent.
- `~/.claude/projects`: the names of an agent's helpers. In detailed mode, also the end of the chats that are working or need you.
- The list of running processes, to check that an agent is still alive. For a resting agent, also how its shells were started, to see if a command still runs.

The `.key` files next to the status files are never opened.

It saves only its own settings, and it never goes online. On Windows it also adds itself to your startup apps, but only when you turn on **Open when I log in**.

Only the newest version on `main` gets fixes.
