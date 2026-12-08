<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/banner-dark.svg">
  <img alt="implock: Write a C# method signature and a doc comment once; a model writes the body once, and a committed lock file keeps it, so builds never call a model." src=".github/readme/banner-light.svg" width="100%">
</picture>

<p>
  <a href="https://github.com/Egoushka/implock/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/Egoushka/implock/actions/workflows/ci.yml/badge.svg"></a>
  <a href="LICENSE"><img alt="Licence: MIT" src="https://img.shields.io/badge/licence-MIT-5f5a51"></a>
</p>

Write a C# method signature and a doc comment once; a model writes the body once, and a committed lock file keeps it, so builds never call a model.

<!-- readme:status:start -->
**Active**. I work on it this month.
<!-- readme:status:end -->

Model-written code is easy to get and hard to trust twice: regenerate it and the body changes, and nothing records
what the model was asked. In implock a partial method marked `[Implement]` is the spec: its signature, its XML doc
comment and optional named tests. A model fills in the body one time, the body goes into `implement.lock`, which you
review and commit like any other file, and a Roslyn source generator (a compiler plug-in that adds code at build time)
emits the body from the lock. Change the spec and the entry goes stale, so the build tells you.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/demo-dark.svg">
  <img alt="Terminal recording: the spec, its locked body, check and report on the samples in this repo" src=".github/readme/demo-light.svg">
</picture>

<sub>Recorded by readme-kit from the samples in this repo: a spec, its entry in <code>implement.lock</code>, <code>implock check</code>, and <code>implock report</code> finding 3 input classes where the generated body is looser than the hand-written one.</sub>

## Quickstart

Needs the .NET 10 SDK and git; no model and no account. This checks that the sample's lock covers every spec, then
compares a hand-written method with a generated one:

```sh
git clone https://github.com/Egoushka/implock && cd implock
dotnet run --project src/Implock.Cli -- check samples/Implock.Sample
dotnet run --project src/Implock.Cli -- report --original samples/report/Original.cs \
  --generated samples/report/Generated.cs --method ReportSample.Slugs.Slug
```

`check` exits 0 with `implock: 2 method(s) locked`; `report` prints a table of the input classes where the two bodies
disagree. implock is not on NuGet yet, so it runs from a clone.

When something does not work, `implock doctor` prints a paste-able report of your setup, with nothing secret in it and nothing sent anywhere; attach it to a bug report.

Building a project that uses the generator (`dotnet run --project samples/Implock.Sample`) fails today with CS9057: the
generator references a newer compiler (5.12) than the .NET 10 SDK runs (5.9). That is
[issue #28](https://github.com/Egoushka/implock/issues/28).

### Lock a body with your own model

This calls a model, so it needs a model command on your machine that reads a prompt on stdin and prints a method body
on stdout. The default is `claude -p` ([Claude Code](https://docs.anthropic.com/claude-code), signed in):

```text
dotnet run --project src/Implock.Cli -- generate samples/Implock.Sample --model "claude -p"
```

Add a body with `implock generate samples/Implock.Sample --model "your-command"`. The default model command is `claude -p`; `IMPLOCK_MODEL` and `--model` override it. `--prune` drops lock entries whose method no longer exists. `--regen ID[,ID...]` regenerates the listed methods (ids as written in `implement.lock`, separated by commas outside `<>`, `()` and `[]`) even when their lock entry is current; an empty list or an id that names no `[Implement]` method exits 2, and a refused body leaves the previous entry in place. The prompt carries signature-only outlines (no bodies) of the containing type's other members, of the project types used in the method's signature, and, one level deeper, of the project types those outlines' members name (at most 12 of them; a closing line counts the rest, so the prompt stays bounded; nested types are expanded, but the types their members name are not followed); the spec hash does not include them. Exit codes: 0 ok, 1 findings, 2 usage or failure.

## What it does

- `[Implock.Implement("name: Call(1) == 2", ...)]` on a bodiless partial method marks it as a spec.
- The generator hashes the spec (SHA-256 over the normalized signature, doc comment and attribute arguments) and emits the body stored under that hash.
- Missing, stale and orphaned entries are compiler diagnostics: IMPL001, IMPL002 and IMPL003. A malformed lock or a body that does not parse is IMPL004.
- `implock generate` asks a model command for each missing body, checks that it compiles, and writes the lock. The lock is plain text and deterministic, so a diff shows exactly what changed ([ADR 0001](docs/adr/0001-lock-format.md)).
- `implock report` compares a hand-written body with a generated one and lists the input classes where the original rejects and the generated body accepts: the places the model is looser than you were.

## What it does not do

- No API client, no network code and no keys. The model is a command you name; `implock` pipes the prompt to its
  stdin and reads the body from its stdout.
- The build never calls a model. Only `implock generate` does.
- A body is checked to compile, not to behave: `generate` refuses a body that does not parse or does not compile, and
  the `[Implement]` tests are part of the spec text, not run by the generator.
- It is not published to NuGet yet.

## How it works

```mermaid
flowchart LR
    Spec["partial method + [Implement] + doc comment"] --> Hash["spec hash"]
    Hash --> Check{"lock entry matches?"}
    Lock[("implement.lock")] --> Check
    Check -->|yes| Gen["generator emits body"]
    Check -->|no| Diag["build diagnostic IMPL001 or IMPL002"]
    Diag --> Cli["implock generate"]
    Cli --> Model["your model command"]
    Model --> Lock
    Gen --> Build["normal build, no model call"]
```

The generator never reads a model; it reads `implement.lock` from the project's `AdditionalFiles`, keyed by method id and spec hash. The CLI is the only place a model is called, and it runs the generator again over the new entry before it saves it. A body is refused if it does not parse or if the generated file has compile errors.

`report` compiles both files in memory, draws inputs for every parameter by class (empty, whitespace, small, large, negative and so on, capped at 5000 combinations, fixed by `--seed`), runs both methods and classifies each class as looser, stricter, differs or agree.

Limits, stated plainly:

- Project loading reads the `.cs` files in one directory. It references the runtime's assemblies and, when the project has been restored, the compile assemblies its NuGet packages list in `obj/project.assets.json`; it never restores or downloads anything. Project-to-project references, framework references beyond the runtime's own (such as ASP.NET Core) and a custom intermediate output path are not seen, so a spec whose signature uses such a type cannot be locked: `generate` refuses it, exits 2 and suggests `dotnet restore` when the assets file is missing or incomplete. Compiler settings (`Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`, `WarningsAsErrors`, `WarningsNotAsErrors`, `NoWarn`, `WarningLevel`) come from the unconditional property groups of the project file and its `Directory.Build.props` chain, with `$(Property)` references expanded, and are handed to the C# compiler's own option parser, so `nullable`, bare numbers and either separator mean what they mean to `csc`; a value `csc` rejects exits 2. Without `WarningLevel`, the level follows the SDK's rule: 9999 under `AnalysisLevel` `preview`, 4 for .NET Framework, the target's major version for .NET 5 and later or .NET Core, and 4 otherwise; with several targets, the highest of them. Conditions, imports and property functions are not evaluated. Verification counts compile errors only, not behaviour, so a warning the build turns into an error is refused and a plain warning is kept.
- `report` handles static, non-generic methods whose parameters are string, int, long, double, bool or char. Fuzzing finds only what the input classes and seed reach, so no finding is not a proof.
- The sample bodies in `samples/Implock.Sample/implement.lock` came from a scripted stand-in command, not a real model.

## Numbers

| Claim | Value | Source |
|---|---|---|
| Automated tests | 106 (78 + 28), 0 failed | `dotnet test --project` on each project under `tests/` at this commit |
| Planted looser cases found in the sample pair | 3 input classes of 48 | `implock report` on `samples/report` |
| Looser classes for an identical pair | 0 | `ReportTests` in `tests/Implock.Cli.Tests` |

## Docs

- [Guide](https://hrabovskyi.online/projects/implock/docs/) (also in [docs/guide](docs/guide/index.md)).
- [ADR 0001: lock format](docs/adr/0001-lock-format.md): why a plain-text lock.
- [THREAT-MODEL.md](THREAT-MODEL.md): prompts built from source, model output that gets compiled, dependencies, workflows.
- [CLAUDE.md](CLAUDE.md): commands that prove a change and the engineering contract.

## Help and feedback

- **Something broke or surprised you:** [open an issue](https://github.com/Egoushka/implock/issues/new/choose). Say
  what you ran, the output of `implock --version` (or the commit you cloned) and the diagnostic id (IMPL001 to IMPL004)
  or exit code you got.
- **A security problem:** follow the [security policy](https://github.com/Egoushka/implock/security/policy), not a
  public issue.

## Licence

MIT, see [LICENSE](LICENSE).

<!-- readme:footer:start -->
---

<sub>Made by [Yehor Hrabovskyi](https://hrabovskyi.online) · [MIT licence](LICENSE).</sub>
<!-- readme:footer:end -->
