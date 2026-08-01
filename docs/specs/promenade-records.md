# Promenade Speedrun Records

## Why

Completed Promenade speedruns need durable local personal bests so later Promenade runs can display the same split comparisons as native difficulties.

## Scope

This spec covers completed-run validation, personal-best selection, Classic/Onnamusha isolation, local persistence, and exposure to Furi during an active Promenade speedrun.

## Rules

### Only complete runs become records

`{#promenade-records::complete-runs-only}`

The canonical Promenade order is the standard ten-boss order used by Furi Medium speedruns:

1. `LAW`
2. `NEMESIS`
3. `WISE`
4. `SCALE`
5. `FATHER`
6. `WING`
7. `MAZE`
8. `CHALLENGER`
9. `HORN`
10. `MOTHERSHIP`

A run becomes a personal best only when it contains exactly one valid split for every canonical boss and no other boss. Split times must be finite and strictly positive; hits and KO must be non-negative. The command is executed only after Furi has recorded the final boss split.

The canonical list is owned by this mod. A Furi update that changes the Medium speedrun order requires an explicit spec and code update rather than silently changing existing records.

### Personal-best dimensions match Furi

`{#promenade-records::best-dimensions}`

The fastest complete run supplies all stored split times. The complete run with the fewest total hits supplies all stored split hit counts. The complete run with the fewest total KO supplies all stored split KO counts. This intentionally creates a composite personal best that may not represent one run actually performed.

When totals are equal for a dimension, the newer completed run supplies that dimension, matching Furi's current `GlobalSpeedrunData.BestSpeedrun` behavior.

### Characters have independent records

`{#promenade-records::character-isolation}`

Classic and Onnamusha records never replace or contribute values to each other.

### Records survive a local round trip

`{#promenade-records::local-round-trip}`

Saving and reloading records preserves every boss ID, time, hit count, KO count, and character association. Times are stored as invariant-culture floating-point seconds without application-level rounding; Furi remains responsible for display truncation. Values reconstructed manually from screenshots are approximate imports.

The current text format is the initial unversioned format. It remains readable until an explicit migration is specified. Comments and unknown sections are ignored. A file containing data but no recognized Classic or Onnamusha section is considered unreadable and is not overwritten.

### Corruption is isolated by character

`{#promenade-records::corruption-isolation}`

An invalid or incomplete Classic section does not remove a valid Onnamusha record, and vice versa. Invalid sections, malformed lines, duplicate boss splits, and unknown boss IDs do not become personal bests. Duplicate sections for the same character are treated as successive record candidates and merged using the normal personal-best rules.

### Persistence failures do not damage the previous record

`{#promenade-records::safe-persistence}`

A failed read is retried by the next operation. A failed write reported by the filesystem leaves the previous complete file intact and must not prevent Furi from finishing the run. This guarantee covers reported I/O failures and atomic replacement support; it does not claim durability against physical disk failure, unsupported filesystem semantics, or power loss without an `fsync`.

### Furi exposure remains scoped to active runs

`{#promenade-records::active-run-only}`

The mod substitutes local records only while the current game is an Easy/Promenade speedrun. Native behavior remains unchanged in other contexts and difficulties.

### Safe Mode is unavailable during Promenade speedruns

`{#promenade-records::safe-mode-disabled}`

While an Easy/Promenade speedrun is active, Furi's Safe Mode is forced inactive and its option is hidden from the options menu. This disables every Safe Mode command, including god mode, weaken, lock phase, skip phase, and skip fight. Direct attempts to enable player `godMode` are also converted to `false`.

The user's saved `AllowSafeMode` preference is not changed. The option and native Safe Mode behavior remain available in Story, Practice, the main menu, and non-Promenade speedruns. Enemy invincibility, dodge invincibility, and temporary combat invincibility are unaffected.

## Acceptance criteria

- The canonical boss IDs and order are explicit and stable.
- A run missing a canonical boss, containing an unknown or duplicate boss, or containing a zero/invalid value is rejected and does not replace an existing personal best.
- Given runs optimized for different dimensions, the stored composite record combines time, hits, and KO using Furi's rules.
- Given equal totals for one dimension, the newer run supplies that dimension.
- Saving an Onnamusha run leaves the Classic record unchanged.
- Saving and loading under a non-English system culture preserves exact invariant-culture values.
- A valid character section remains available when the other section is corrupt.
- A file containing only an unknown format or section is not overwritten.
- File-system failures are logged and do not escape through Harmony patches.
- Medium and Hard speedruns continue to use Furi's native records.
- Safe Mode remains inactive and its menu option remains hidden during an active Promenade speedrun.
- Every Safe Mode command is unavailable during that run, and player god mode cannot be enabled directly.
- The saved Safe Mode preference and behavior outside an active Promenade speedrun remain untouched.

## Design constraints

- Domain code has no dependency on Unity, BepInEx, Harmony, or file I/O.
- Application code contains a command, a query, and `IPromenadeRecordStore` in one flat folder.
- Furi and filesystem concerns are outer adapters.
- No command/query bus, dependency-injection framework, CQRS read model, or event sourcing.

## Out of scope

- Online leaderboards.
- Displaying Promenade records from the main menu.
- Persisting unfinished runs.
- Concurrent writes from multiple Furi processes; one writer is assumed.
- Guaranteeing persistence through physical disk failure or sudden power loss.
