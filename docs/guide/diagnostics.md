---
title: "Diagnostics"
description: "The four compiler diagnostics implock reports, IMPL001 to IMPL004: what each means and what to do."
order: 4
section: "Reference"
---

The generator reports these diagnostics at build time. `implock check` prints the same ones. All four use the category `Implock`.

| Id | Severity | Meaning | Fix |
|---|---|---|---|
| `IMPL001` | error | No `implement.lock` entry for an `[Implement]` method. | Run `implock generate`. |
| `IMPL002` | error | The lock entry is stale: the signature, doc comment or tests changed since the body was written. | Run `implock generate`. Use `--regen` to rewrite an entry that is still current. |
| `IMPL003` | warning | A lock entry matches no `[Implement]` method. | Run `implock generate --prune`. |
| `IMPL004` | error | The lock or a body in it is invalid. The message says why. | See below. |

## Messages

- `IMPL001`: `No implement.lock entry for '<id>'; run 'implock generate'`
- `IMPL002`: `The implement.lock entry for '<id>' is stale because the signature, doc comment or tests changed; run 'implock generate'`
- `IMPL003`: `The implement.lock entry '<id>' matches no [Implement] method; run 'implock generate --prune'`

## The messages of `IMPL004`

| Message starts with | Cause |
|---|---|
| `implement.lock is malformed:` | The lock cannot be parsed. The text after the colon says where. |
| `More than one implement.lock is part of the compilation; keep exactly one.` | Two lock files are listed as `AdditionalFiles`. |
| `Two [Implement] methods share the id '<id>'.` | Two specs have the same method id. |
| `The lock body for '<id>' is refused:` | The body in the lock failed validation. The reason is one of: `the body is not a block`, `the body does not parse: ...`, `the body closes the method early or has text after it`, `the body contains a preprocessor directive`. |

A hand-edited lock is the usual cause. Regenerate the entry with `implock generate --regen <id>`, or restore the lock from version control.

## What a "method id" is

The id is the method's full name with its parameter types, as written in the lock: `Implock.Sample.Text.WordCount(string)`. The [lock format](how-it-works.md) shows where it appears.
