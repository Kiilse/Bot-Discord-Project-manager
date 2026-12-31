# CLAUDE.md: Discord management bot

Project rules for Claude Code. My global preferences still apply (explain concepts, confidence tags, no em dashes). If this file and a request conflict, stop and tell me which rule is in the way.

## 1. What we are building

A Discord bot that manages one private server for a small dev group. My AI agents send it requests. It checks them, asks me to approve, executes, and keeps a trace.

**The one idea to protect:** agents choose from actions coded in this repo. They never send code.

### Phases

Do not start a phase before the previous one is done and I have said go.

| Phase | Result | Hosting |
|---|---|---|
| 1. Setup CLI | Creates the server structure from a config file, run by hand | None, my PC |
| 2. Bot | Receives requests, approval buttons, audit log | Always-on server (not available yet) |
| 3. GitHub workflows | Triggers listed GitHub Actions workflows | Same as phase 2 |

Phase 1 must produce action classes that phase 2 reuses as they are.

### Out of scope

- Running scripts, shell commands or code received at runtime
- Deleting channels, roles, messages or members; kicking or banning
- Reading or analysing members' messages
- Managing several servers
- A web dashboard

## 2. Security rules (non-negotiable)

Never relax these to make a test pass or a feature simpler. If a task seems to need it, stop and ask.

1. **No dynamic execution.** No `Process.Start`, no Roslyn scripting, no `eval`, no `Assembly.Load` on received data. No "run anything" action, even behind a flag or in dev.
2. **Allowlist.** An unknown action is rejected. An unknown JSON field is rejected too, not ignored.
3. **Agent input is untrusted.** An agent can be wrong or manipulated by a page it read (prompt injection). Validate type, length, format and allowed values.
4. **Human approval on every write.** Only read-only actions run without it. Each action declares its risk level in code; the request cannot set or change it.
5. **Check the approver's user ID** on every click, against configuration. Seeing the button is not permission. An agent can never approve.
6. **An approval covers one exact request.** Store a hash of the validated payload and compare it before executing. An approval works once and expires after 24 hours.
7. **The approval message is built from validated parameters.** Any text written by the agent is shown separately and labelled "Agent's reason, not verified".
8. **No mentions from agent text.** Send every message with `AllowedMentions.None`, except mentions explicitly built by our code.
9. **Least privilege.** Never request the `Administrator` permission. Any new Discord permission, gateway intent or GitHub scope needs my approval, with the reason in the PR.
10. **Secrets stay out of Git, logs, errors, audit entries and Discord messages.** This covers the bot token, webhook URLs, agent keys and GitHub tokens. A webhook URL is a secret: whoever has it can post.
11. **Never ask me to paste a secret in the chat.** Tell me which variable to set. If you see a secret, say so and tell me to rotate it, without repeating it.
12. **Fail closed.** If validation, the approver check or the audit write fails, do not execute.

## 3. Request lifecycle

```
Received -> Rejected
         -> Pending -> Refused | Expired
                    -> Approved -> Executing -> Succeeded | Failed
```

- Transitions are atomic. Two clicks on Approve must execute once.
- Write the audit entry before executing, then update it with the result.
- Check the Discord state again just before executing. It may have changed since the request.
- After a crash, a request found in `Executing` is reported to me. It is never replayed automatically.
- Audit fields: request ID, agent, action, validated parameters, approver, timestamps, result.

Example request:

```json
{
  "requestId": "0b8f6f0e-6a53-4a3c-9d0e-3f0c7b1f2a11",
  "action": "create_channel",
  "parameters": { "name": "trad-bot", "category": "PARTAGE", "type": "forum" },
  "reason": "Project validated"
}
```

Sending the same `requestId` twice returns the first result. It does not create a second request. The agent's identity comes from its key, never from the JSON.

## 4. Architecture

```
src/
  Bot.Core/      Actions, validation, lifecycle, ports. No Discord, HTTP or database reference.
  Bot.Adapters/  Discord, storage and GitHub implementations of the ports
  Bot.Setup/     Phase 1 CLI
  Bot.Host/      Phase 2 bot process (do not create before phase 2)
tests/
  Bot.Core.Tests/
  Bot.Adapters.Tests/
docs/adr/
```

- `Bot.Core` references no other project. An architecture test enforces it.
- **Command pattern:** one action = one class, with its parameters, validation, risk level, preview and execution.
- Actions are registered explicitly in one place. No discovery by reflection: the allowlist must be readable at a glance.
- **Idempotent actions:** running one twice gives the same result with no duplicate. Look for the existing item first.
- If an existing item differs from the config, report it. Do not overwrite it silently.
- No extra layer, generic abstraction or package "for later". Two real uses before an abstraction.

### Adding an action

- [ ] It has a ticket and I agreed to it
- [ ] Strict parameters and validation
- [ ] Risk level declared
- [ ] Preview says exactly what will change
- [ ] Idempotent
- [ ] Tests: valid, invalid, run twice, Discord error
- [ ] Added to the registry and to the README table

## 5. Stack

Versions checked on 2026-12-30.

| Need | Default | Why |
|---|---|---|
| Runtime | .NET 10, C#, nullable enabled, warnings as errors | Same as daily-system |
| Discord | Discord.Net (3.20.2) | Stable and targets .NET 10. NetCord was still in beta |
| Storage (phase 2) | SQLite with EF Core | One process, low volume, no server to run |
| Logs | `ILogger`, structured | Built in |
| Tests | xUnit v3, NSubstitute, Shouldly, ArchUnitNET | Same as daily-system (ADR-017) |
| Coverage | coverlet.MTP | MIT licence, maintained (ADR-0002) |

### Decisions still open

Propose an ADR and wait for my answer. Do not decide alone.

- How agents reach the bot. Starting point: HTTP endpoint on localhost or a private network, one key per agent, keys stored hashed.
- Hosting

Decisions already made are in `docs/adr/`. Tickets are GitHub Issues.

## 6. Discord rules

- Bot account only. Never automate a user account: Discord forbids it.
- Acknowledge every interaction within 3 seconds. Defer first when the work can be longer. The interaction token then lasts 15 minutes.
- Do not enable privileged intents (message content, members, presences). Slash commands and buttons do not need them.
- Refer to channels, roles and users by ID once they are known. Names can change.
- Let the library handle rate limits. No parallel bulk calls.
- Forum channels need Community enabled on the server. Check it at startup and stop with a clear message if it is off.
- The bot can only manage roles below its own highest role.
- Read-only channels need an explicit exception so the bot can still post.
- Reject any interaction from another server.
- Develop against a test server, never the real one.

Bot permissions: View Channels, Send Messages, Send Messages in Threads, Create Public Threads, Create Private Threads, Manage Channels, Manage Roles. The thread permissions let the bot deny them in read-only channels (ADR-0001).

## 7. Target server (phase 1)

Names stay in French. This lives in a config file, not in the code.

| Category | Channels |
|---|---|
| 📌 ACCUEIL | `lisez-moi`, `annonces` (both read-only for members) |
| 💬 QUOTIDIEN | `general`, `check-in` |
| 🧠 PARTAGE | `projets`, `ressources`, `entraide` (forums) |
| 📡 LOGGER | `alertes`, `github` (both read-only for members) |
| 🔊 VOCAL | `Travail en commun` |

Forum tags:

- `projets`: idée, validée, en cours, en pause, terminé, abandonnée
- `ressources`: backend, front, devops, ia, carrière, débutant, avancé
- `entraide`: ouvert, résolu

Phase 2 adds a private `validations` channel, visible to the approver and the bot only.

The CLI has a dry run, on by default. It prints the planned changes. `--apply` is required to write.

## 8. GitHub workflows (phase 3)

- Only workflows listed in configuration: repository, workflow file, allowed inputs.
- Always run the version on the default branch. The agent cannot choose the ref.
- Fine-grained token, limited to the listed repositories, with Actions write only.
- In workflows, never insert an input directly in a `run:` block. Pass it through an environment variable, otherwise it can inject shell commands.

## 9. Code

- Code, comments, commits and docs in English. Text shown in Discord in French.
- Async end to end, with `CancellationToken`. No `.Result`, `.Wait()` or `async void` outside event handlers.
- Expected failures (invalid request, refusal) return a result type. Exceptions are for the unexpected.
- No empty `catch`. Log the context, without secrets.
- Use `TimeProvider`, not `DateTime.Now`, so expiry can be tested. Store UTC.
- Comments explain why, not what.
- New package: say why, check its licence and maintenance, and wait for my yes.

## 10. Tests

- TDD on `Bot.Core`: write the failing test first. Coverage gate of 80% on that project.
- No test calls the real Discord or GitHub API in CI.
- Never delete, skip or weaken a test to get a green build.

Security tests that must always exist for each phase in use:

- Unknown action or unknown field is rejected
- Click by someone who is not the approver does nothing
- Payload changed after approval is not executed
- Expired or already used approval is refused
- Two simultaneous approvals execute once
- `@everyone` in agent text pings nobody
- A secret never appears in logs

## 11. Workflow

- One ticket = one feature = one branch = one PR. No ticket, no feature code.
- Branches: `feature/{ticket}-{slug}`, `fix/{ticket}-{slug}`, `chore/{slug}`. No `#` in the name.
- Conventional Commits, squash merge, 3 days maximum per branch.
- Before coding: restate the goal, list the files you plan to touch, and name the main risk. Wait for my go when it touches section 2 or an open decision.
- Keep the diff to the ticket. Report other problems, do not fix them on the way.
- Never push to `main`, merge a PR, use `--apply` or run anything against the real server without my explicit go.

### Definition of done

- [ ] Build with no warning, all tests green
- [ ] Section 2 checked point by point in the PR
- [ ] README updated if a command, variable or permission changed
- [ ] ADR written if a structural choice was made
- [ ] What you could not verify is stated clearly

### Working with me

- I am comfortable with C#/.NET. Explain Discord concepts and any new pattern the first time you use it.
- I must be able to explain every line in an interview. Prefer simple code to clever code.
- Challenge my design choices. Give plain answers on facts such as build and test status.

## 12. First session

1. Read this file and list anything contradictory or missing.
2. Ask me about the open decisions that block phase 1 only.
3. Propose phase 1 split into tickets of one day at most. Write no code yet.
4. Once I agree, start with the repo skeleton, CI and secret scanning.
