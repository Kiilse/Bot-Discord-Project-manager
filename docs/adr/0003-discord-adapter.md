# ADR-0003: Discord adapter

- Status: accepted
- Date: 2026-12-31

## Context

Phase 1 needs to read, then change, one Discord server from a command run by hand.

## Decisions

1. **`Discord.Net.Rest` only.** It makes plain HTTP calls. Without the gateway (the permanent connection that receives events) there is no intent to request.
2. **The token is checked before use.** .NET repeats an invalid header value in its exception, so a badly pasted token could end up on screen.
3. **Error messages are ours.** They carry the HTTP and Discord error codes, never the text of the exception.
4. **Requests are sent again only after a rate limit.** By default Discord.Net also retries after a timeout or a 502 error. Discord may have handled the first request, so a retried creation could leave a duplicate. The option is set on each request, because `DiscordRestClient` 3.20.2 ignores `DefaultRetryMode`.
5. **Tests replace the HTTP layer of Discord.Net.** The library runs for real, and no test reaches Discord.

## Consequences

- A temporary Discord error stops the command. Running it again is safe, because actions look for the existing item first.
- The fake answers are written by hand. Only a run on the test server proves that they match Discord.
