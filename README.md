# Discord management bot

A bot that manages one private Discord server for a small dev group. AI agents pick from actions coded in this repo, a human approves, the bot executes and keeps a trace. Agents never send code.

Status: phase 1 (setup CLI) in progress. Project rules are in [CLAUDE.md](CLAUDE.md).

## Actions

Agents can only ask for the actions in this table. Anything else is rejected.

| Action | Parameters | Risk |
|---|---|---|
| `create_category` | `name`: 1 to 100 characters, no surrounding spaces, no invisible characters | Write |

No command runs them yet: the CLI comes in a later ticket.

## Server configuration

[src/Bot.Setup/server.json](src/Bot.Setup/server.json) describes the categories and channels to create. Any unknown field, duplicate or invalid name is rejected, and the error names the field.

| Object | Field | Rule |
|---|---|---|
| Category | `key` | Stable name used in requests. 1 to 32 characters among `A-Z`, `0-9`, `-`, `_`. Unique |
| Category | `name` | Name shown in Discord. 1 to 100 characters. Unique |
| Category | `channels` | List of channels, can be empty |
| Channel | `name` | 1 to 100 characters. Unique across the server. Text and forum: lowercase letters, digits, `-` and `_` only |
| Channel | `type` | `text`, `voice` or `forum` |
| Channel | `readOnly` | Optional, `false` by default. Text channels only |
| Channel | `tags` | Optional. Forums only, 20 at most, 1 to 20 characters each |

## Build and test

Requires the .NET 10 SDK.

```bash
dotnet build
dotnet test
```

CI also checks formatting, requires 80% line coverage on `Bot.Core`, and scans the whole Git history for secrets, including Discord bot tokens and webhook URLs.

Decisions are recorded in [docs/adr](docs/adr). Licence: [MIT](LICENSE).
