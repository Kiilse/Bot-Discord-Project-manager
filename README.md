# Discord management bot

A bot that manages one private Discord server for a small dev group. AI agents pick from actions coded in this repo, a human approves, the bot executes and keeps a trace. Agents never send code.

Status: phase 1 (setup CLI) in progress. Project rules are in [CLAUDE.md](CLAUDE.md).

## Actions

Agents can only ask for the actions in this table. Anything else is rejected.

| Action | Parameters | Risk |
|---|---|---|
| `create_category` | `name`: 1 to 100 characters, no surrounding spaces, no invisible characters | Write |

No command runs them yet: the CLI comes in a later ticket.

## Build and test

Requires the .NET 10 SDK.

```bash
dotnet build
dotnet test
```

CI also checks formatting, requires 80% line coverage on `Bot.Core`, and scans the whole Git history for secrets, including Discord bot tokens and webhook URLs.

Decisions are recorded in [docs/adr](docs/adr). Licence: [MIT](LICENSE).
