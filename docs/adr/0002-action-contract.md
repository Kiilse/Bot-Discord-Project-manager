# ADR-0002: Action contract

- Status: accepted
- Date: 2026-12-31

## Context

The phase 1 CLI and the phase 2 bot must run the same actions. Agent input is untrusted, and the allowlist must be readable at a glance.

## Decisions

1. **An action object is always valid.** Its constructor is private. The only ways in are `Create`, for our own code, and the registry, for JSON. Both run the same validation.
2. **The registry is a `switch`.** No reflection, no dictionary to fill at startup. Adding an action means adding a visible line.
3. **The Discord port is passed to `PreviewAsync` and `ExecuteAsync`.** The action itself holds only its parameters.
4. **Expected failures are a `Result<T>`,** including Discord errors, which the adapter translates.
5. **Errors never repeat the agent's text.** It could otherwise reach logs or Discord messages.
6. **Invisible characters are refused in names,** because the approver could read something else than what will be created.
7. **Coverage uses coverlet.MTP** (MIT). `Microsoft.Testing.Extensions.CodeCoverage` measured the same thing but has a proprietary licence.

## Consequences

- Joined emojis such as 👨‍💻 are refused too: they contain an invisible character.
- The contract comes from a single action. Ticket 6 (`create_channel`) is the moment to correct it.
- Two simultaneous runs could both see that a category is missing. Phase 1 runs one command at a time. Phase 2 must run requests one by one.
