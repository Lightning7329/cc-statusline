# cc-statusline

[![License: MIT](https://img.shields.io/github/license/Lightning7329/cc-statusline)](LICENSE)
[![Release](https://img.shields.io/github/v/release/Lightning7329/cc-statusline)](https://github.com/Lightning7329/cc-statusline/releases/latest)
[![CI](https://github.com/Lightning7329/cc-statusline/workflows/CI/badge.svg)](https://github.com/Lightning7329/cc-statusline/actions/workflows/ci.yml)

A custom status line for [Claude Code](https://docs.anthropic.com/en/docs/claude-code/overview). Built with F# and distributed as a self-contained single binary.

Displays context window usage, model name, session cost, rate limit status, and more — with color-coded indicators that shift from green to red as resources are consumed.

![cc-statusline example](img/example.png)

## Install

```bash
curl -fsSL https://raw.githubusercontent.com/Lightning7329/cc-statusline/main/install.sh | sh
```

This will:
1. Download the latest binary for your platform (Linux/macOS, x64/ARM64)
2. Install it to `~/.claude/bin/`
3. Configure Claude Code's `settings.json` automatically

### Options

```bash
# Install a specific version
curl -fsSL https://raw.githubusercontent.com/Lightning7329/cc-statusline/main/install.sh | sh -s -- --version v0.0.1

# Install to a custom directory
curl -fsSL https://raw.githubusercontent.com/Lightning7329/cc-statusline/main/install.sh | sh -s -- --dir /usr/local/bin

# Configure a specific settings scope (user, project, or local)
curl -fsSL https://raw.githubusercontent.com/Lightning7329/cc-statusline/main/install.sh | sh -s -- --scope project
```

### Manual setup

1. Download and extract the binary:
   ```bash
   # Using curl (replace OS and ARCH as needed: linux/osx, x64/arm64)
   curl -fsSL https://github.com/Lightning7329/cc-statusline/releases/latest/download/statusline-linux-x64.tar.gz | tar -xz

   # Or using gh CLI
   gh release download --repo Lightning7329/cc-statusline --pattern 'statusline-linux-x64.tar.gz' && tar -xzf statusline-linux-x64.tar.gz
   ```
2. Place it in your PATH:
   ```bash
   mkdir -p ~/.claude/bin
   mv statusline ~/.claude/bin/
   chmod +x ~/.claude/bin/statusline
   ```
3. Add the following to your Claude Code `settings.json`:
   ```json
   {
     "statusLine": {
       "type": "command",
       "command": "~/.claude/bin/statusline"
     }
   }
   ```

## Segments

| Segment           | Description                                                          |
| ----------------- | -------------------------------------------------------------------- |
| Working directory | Current directory, shortened against project / added dirs / `$HOME`  |
| Git branch        | Branch, or short hash when detached; cyan `(wt) branch` in worktree  |
| Model name        | Model with effort and fast mode (e.g. `opus-5-5 (high, fast)`)       |
| Version           | Claude Code version (e.g. `v2.1.90`)                                 |
| Context window    | Progress bar, usage and tokens, see [below](#context-window)         |
| Lines changed     | Lines added / removed this session (`+156/-23`, green / red)         |
| Cost              | Session cost in USD                                                  |
| Session duration  | Elapsed wall-clock time this session (`⏳ 1h 12m 3s`)                |
| Rate limit        | Remaining requests for context, 5-hour, and 7-day windows            |
| Prompt cache      | Prompt cache hit ratio and state, see [below](#prompt-cache)         |

### Context window

The `ctx` segment shows how full the context is, e.g. `50% (200k/400k)`. Since Claude Code v2.1.336,
the percentage and the limit are relative to the [auto-compact window](https://code.claude.com/docs/en/model-config#context-window-and-auto-compaction)
(the model's full context window when auto-compact is off). Claude Code doesn't pass that window to
status lines, so a limit that matches neither the model's window nor the 400k default is estimated
from the percentage and shown with `~` (e.g. `~470k`). Below 20% usage such an estimate is too rough,
and the limit is shown as `-` (`18% (82k/-)`).

### Prompt cache

The 🔥 / 🧊 segment shows the state of Claude's prompt cache for the main conversation.

| Display                    | Meaning                                                              |
| -------------------------- | -------------------------------------------------------------------- |
| `🔥 92% warm until 14:32` | The cache is warm and expires at 14:32                               |
| `🧊 92% cold`             | The cache has gone cold, so the next request re-caches the conversation |

`92%` is the share of input tokens read from the cache over the whole session, so it doesn't change when the cache goes cold. The segment is hidden until the first API response, and when prompt caching isn't reported. It requires Claude Code v2.1.251 or later; on earlier versions the segment is simply hidden.

## Requirements

- Linux (x64, ARM64) or macOS (Intel, Apple Silicon)
- Claude Code **v2.1.119 or later** (see [CHANGELOG.md](CHANGELOG.md) for details)
- A font that includes Powerline glyphs (`U+E0A0`), required to render the git branch icon
   - e.g. [Nerd Fonts](https://www.nerdfonts.com/), [Powerline-patched fonts](https://github.com/powerline/fonts), or [Cascadia Code PL](https://github.com/microsoft/cascadia-code)
   - Some terminals (kitty, WezTerm, VS Code) can also supply these glyphs via font fallback.

## Troubleshooting

If the status line shows `statusline error: ...` (`unexpected error`, `invalid JSON`, or
`missing or invalid field`), details are appended to
`$XDG_STATE_HOME/cc-statusline/error.log` (default: `~/.local/state/cc-statusline/error.log`;
falls back to the system temp directory, e.g. `/tmp/cc-statusline/error.log`, when neither is available).
The error message shows the log path when the entry was written.
Each entry contains the error details (the exception with stack trace, or the JSON deserialization
error such as which field is missing) and the JSON input received from Claude Code,
so you can reproduce it with `cat input.json | statusline`. The log is reset once it exceeds 1 MB.

## Development

See [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) for build instructions and local testing.

## License

[MIT License](LICENSE)
