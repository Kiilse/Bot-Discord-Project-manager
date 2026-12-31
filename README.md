# Discord management bot

A bot that manages one private Discord server for a small dev group. AI agents pick from actions coded in this repo, a human approves, the bot executes and keeps a trace. Agents never send code.

Status: phase 1 (setup CLI) in progress. Project rules are in [CLAUDE.md](CLAUDE.md).

## Actions

Agents can only ask for the actions in this table. Anything else is rejected.

| Action | Parameters | Risk |
|---|---|---|
| `create_category` | `name`: 1 to 100 characters, no surrounding spaces, no invisible characters | Write |

## Setup CLI

The CLI compares the Discord server with the configuration and prints what it would create. For now it only handles categories, and it cannot write.

### Prepare Discord

1. Use a **test server**, with Community enabled in its settings. Forums need it.
2. In the [Discord developer portal](https://discord.com/developers/applications), create an application with a bot. Do not enable any privileged intent.
3. Invite the bot with this link, after replacing `APPLICATION_ID`:
   `https://discord.com/oauth2/authorize?client_id=APPLICATION_ID&scope=bot&permissions=378225560592`

The link asks for these permissions: View Channels, Send Messages, Send Messages in Threads, Create Public Threads, Create Private Threads, Manage Channels, Manage Roles. [ADR-0001](docs/adr/0001-phase-1-decisions.md) gives the reasons.

### Run it

| Variable | Content |
|---|---|
| `DISCORD_BOT_TOKEN` | Bot token. Secret: never commit it or paste it in a chat |
| `DISCORD_SERVER_ID` | Server ID: enable Developer Mode in Discord, right-click the server, Copy Server ID |

PowerShell 7 (the token is typed hidden, and stays out of the history):

```powershell
$env:DISCORD_BOT_TOKEN = Read-Host -MaskInput "Token"
$env:DISCORD_SERVER_ID = "YOUR_SERVER_ID"
dotnet run --project src/Bot.Setup
```

Bash:

```bash
read -rs DISCORD_BOT_TOKEN && export DISCORD_BOT_TOKEN
export DISCORD_SERVER_ID=YOUR_SERVER_ID
dotnet run --project src/Bot.Setup
```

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
