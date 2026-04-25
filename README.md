# gh-inbox

> Your GitHub notifications, in the terminal. Stop context-switching to the browser.

## Why?

GitHub has no native `gh notifications` command. Every time you want to triage your notification inbox, you have to open a browser, navigate to github.com/notifications, and click through a slow web UI.

**gh-inbox** brings the entire GitHub notification experience to your terminal with a fast, keyboard-driven TUI — like a terminal email client for GitHub.

## Features

- 📬 **Rich Notification List** — See all your notifications with repo, type, reason, and unread status
- 🔍 **Smart Filtering** — Filter by repo, type (issue/PR/release), reason (mention, review-requested, assign, etc.), read/unread
- 📄 **Inline Preview** — View PR/issue titles, authors, labels, and CI status without leaving the terminal
- ⚡ **Quick Actions** — Mark as read, unsubscribe, or open in browser with single keystrokes
- 🏷️ **Grouping** — Group notifications by repository for easier triage
- ⌨️ **Vim-style Navigation** — `j`/`k` to move, `r` to read, `o` to open, `u` to unsubscribe, `q` to quit
- 🌐 **GitHub CLI Integration** — Uses your existing `gh` authentication — no extra tokens needed

## Installation

### From Source

```bash
git clone https://github.com/yourusername/gh-inbox.git
cd gh-inbox
dotnet publish -c Release -r win-x64 --self-contained -o publish
# Output: publish/gh-inbox.exe
```

### Requirements

- .NET 9 SDK (or runtime for non-self-contained builds)
- [GitHub CLI](https://cli.github.com/) (`gh`) installed and authenticated

## Usage

```bash
# Launch the TUI
gh-inbox

# List notifications in plain text (for scripting)
gh-inbox list

# List only unread notifications
gh-inbox list --unread

# List notifications for a specific repo
gh-inbox list --repo owner/repo

# List only PR review requests
gh-inbox list --reason review-requested

# Mark a notification as read
gh-inbox read <notification-id>

# Mark all notifications in a repo as read
gh-inbox read --repo owner/repo

# Unsubscribe from a thread
gh-inbox unsubscribe <notification-id>
```

## Keyboard Shortcuts (TUI)

| Key | Action |
|-----|--------|
| `j` / `↓` | Move down |
| `k` / `↑` | Move up |
| `g` | Go to top |
| `G` | Go to bottom |
| `r` | Mark as read |
| `R` | Mark all visible as read |
| `u` | Unsubscribe |
| `o` | Open in browser |
| `p` | Preview details |
| `f` | Filter menu |
| `?` | Help |
| `q` / `Esc` | Quit |

## Demo

```
┌─ GitHub Notifications (12 unread) ─────────────────────────────┐
│ Filter: [all]  Repo: [all]  Type: [all]  Reason: [all]        │
├────────────────────────────────────────────────────────────────┤
│  🔔 cli/cli           PR #12273  Fine Grained Code Review...  │
│     👤 mislav    review-requested    2 hours ago               │
│                                                                │
│  🔔 cli/cli           Issue #659   Ability to read notifica...│
│     👤 vilmibm   mention             5 hours ago               │
│                                                                │
│  🔄 facebook/react    PR #28761    Fix hydration mismatch...  │
│     👤 gnoff     team-mentioned      1 day ago                 │
│                                                                │
│  📝 golang/go         Issue #67890  runtime: unexpected st... │
│     👤 dmitshur  assign              2 days ago                │
│                                                                │
├────────────────────────────────────────────────────────────────┤
│ [r] read  [u] unsub  [o] open  [p] preview  [f] filter  [?] help│
└────────────────────────────────────────────────────────────────┘
```

## Contributing

Contributions welcome! This is an open-source tool built by developers, for developers.

## License

MIT
