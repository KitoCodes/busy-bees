# Security

Found a way to misuse Busy Bees? Please don't open a public issue. Use **Report a vulnerability** on the repository's **Security** tab.

What it reads, all on your own Mac:

- `~/.claude/sessions`: one small status file for each running agent.
- `~/.claude/projects`: the names of an agent's helpers. In detailed mode, also the end of the chats that are working or need you.
- The list of running processes, to check that an agent is still alive.

It saves only its own settings, and it never goes online.

Only the newest version on `main` gets fixes.
