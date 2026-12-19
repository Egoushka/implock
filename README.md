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

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/demo-dark.svg">
  <img alt="Terminal recording: the spec, its locked body, check and report on the samples in this repo" src=".github/readme/demo-light.svg">
</picture>

<sub>Recorded by readme-kit from the samples in this repo: a spec, its entry in <code>implement.lock</code>, <code>implock check</code>, and <code>implock report</code> finding 3 input classes where the generated body is looser than the hand-written one.</sub>

## Why

Model-written method bodies change when you regenerate them, and nothing records what the model was asked. implock treats a partial C# method (a method whose body can be supplied in another generated file) marked with `[Implement]` as the spec: its signature, XML doc comment, and optional named tests. A model fills the body once, the command-line tool stores it in `implement.lock` for review and commit, and a Roslyn source generator (a compiler plug-in that adds code at build time) emits the body from the lock. Builds never call a model; changing the spec makes the lock entry stale.

## Who uses it

| Person | Job | Command |
|---|---|---|
| C# developer using a model for method bodies | Keep a model-written body reviewed and stable across builds | `implock generate path/to/project --model "your-command"` then commit `implement.lock` |
| C# developer reviewing a generated body | See where a generated body accepts inputs the hand-written one rejects | `implock report --original Original.cs --generated Generated.cs --method Namespace.Type.Method` |
| Maintainer of a project with locked specs | Check that every spec has a current lock entry before building or merging | `implock check path/to/project` |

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

## Measured

| Claim | Value | Source | Reproduced |
|---|---|---|---|
| Automated test cases ([Fact]/[Theory] in `tests/`) | 93 (73 CLI + 20 Generator) | `grep -R "^\s*\[(Fact\|Theory)\]" tests` on this commit (2026-12-19) | yes, by source count; not run as `dotnet test` in this environment |
| Looser input classes found by `report` on the included sample pair | 3 of 48 input classes explored | `dotnet run --project src/Implock.Cli -- report --original samples/report/Original.cs --generated samples/report/Generated.cs --method ReportSample.Slugs.Slug` (see `docs/claims.md`) | not run now (no dotnet in this environment); command and sample files are in the repo |
| Looser input classes for an identical pair | 0 | `ReportTests.Reports_zero_for_an_identical_pair` in `tests/Implock.Cli.Tests/ReportTests.cs` | not run now (no dotnet in this environment) |
| Sample lock covers the sample specs | 2 method(s) locked | `dotnet run --project src/Implock.Cli -- check samples/Implock.Sample` (sample: `samples/Implock.Sample/`) | not run now (no dotnet in this environment); lock and spec files present |

What is not measured: correctness of generated bodies beyond compilation checks; security of model output; performance; real-model quality (the committed sample lock bodies came from a scripted stand-in command, recorded in `CLAUDE.md` and `docs/guide/quickstart.md`).

## What it does not do

- No API client, no network code, and no keys. The model is a command you name; `implock` pipes the prompt to its standard input and reads the body from its standard output.
- The build never calls a model. Only `implock generate` calls a model command.
- A body is checked to compile, not to behave. `generate` refuses a body that does not parse or does not compile; the named tests in `[Implement]` are part of the spec text, not run by the generator.
- `report` is bounded differential fuzzing (it tries sampled inputs), not a proof. No finding does not mean no difference.
- Not published to NuGet yet.
- Project loading reads `.cs` files in one directory and restored NuGet compile assemblies from `obj/project.assets.json`. It does not see project-to-project references, framework references beyond the runtime (such as ASP.NET Core), or a custom intermediate output path.
- `report` handles public static, non-generic methods whose parameters are `string`, `int`, `long`, `double`, `bool`, or `char`.

Known issue: building a project that uses the generator can fail with CS9057 when the generator references a newer compiler than the SDK runs (tracked as [issue #28](https://github.com/Egoushka/implock/issues/28)).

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

The generator reads `implement.lock` from the project's `AdditionalFiles`, keyed by method id and spec hash. It never calls a model. The CLI is the only place a model is called, and it verifies the body by parsing it and compiling the generated file before saving the lock. The lock format and spec hash are described in [ADR 0001](docs/adr/0001-lock-format.md) and [How it works](docs/guide/how-it-works.md).

## Status

Preview (v0.1.0, 2026-12-08). The public surface (attribute, diagnostic IDs, lock format/spec hash, CLI commands/flags/exit codes) is documented in [CLAUDE.md](CLAUDE.md). Breaking changes to that surface need a major version once a stable version ships.

## Help and feedback

- [Guide](docs/guide/index.md): quickstart, configuration, diagnostics, how it works, report, troubleshooting.
- [Claims and measurements](docs/claims.md): each measured claim, command, and last recorded result.
- [ADR 0001: lock format](docs/adr/0001-lock-format.md).
- [THREAT-MODEL.md](THREAT-MODEL.md): prompt contents, model output, dependencies, workflows.
- [CLAUDE.md](CLAUDE.md): engineering contract and commands that prove a change.

For a bug or unexpected result, open an issue at [github.com/Egoushka/implock/issues/new/choose](https://github.com/Egoushka/implock/issues/new/choose). Include the command you ran, the full output and exit code, `implock --version` (or the commit you cloned), and the diagnostic ID (IMPL001 to IMPL004) if one was printed. Do not paste secrets. For a security problem, follow [THREAT-MODEL.md](THREAT-MODEL.md) and report privately through the repository security policy if one is configured.

## Licence

MIT. See [LICENSE](LICENSE).
