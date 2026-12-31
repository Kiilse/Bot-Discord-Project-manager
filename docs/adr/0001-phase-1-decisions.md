# ADR-0001: Phase 1 decisions

- Status: accepted
- Date: 2026-12-30

## Context

CLAUDE.md left some decisions open, and a check against the Discord docs and the Discord.Net 3.20.2 source showed gaps.

## Decisions

1. **Repository:** public, MIT licence.
2. **Tickets:** GitHub Issues, one issue per ticket, same number.
3. **Git:** one initial commit on `main`, then pull requests only. The first session uses the branch its tool imposes, `claude/serene-edison-fqcw5n`.
4. **Bot permissions:** drop Manage Webhooks, which phase 1 does not use. Add Send Messages in Threads, Create Public Threads and Create Private Threads. A bot can only deny a permission it holds, and denying Send Messages alone does not stop replies in threads.
5. **Forum tags:** create the forum, then set its tags with an update. Discord.Net refuses more than 5 tags at creation and accepts 20 on update. If the second call fails, the next `--apply` adds the missing tags. Existing tags are never changed or removed.
6. **Approval in phase 1:** `--apply` plus a typed confirmation. Approval buttons and the audit log arrive in phase 2.
7. **Names:** each category has a stable key (`PARTAGE`) and a display name (`🧠 PARTAGE`) in the config.

## Consequences

- Creating a forum is not atomic: it can exist for a moment without its tags.
- Phase 1 stores no IDs and finds items by name. An item renamed by hand is not recognised and would be created again.
- Discord requires Administrator to enable Community, so the owner enables it by hand.
