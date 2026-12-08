---
title: "Configuration"
description: "Every implock command, flag, environment variable and exit code, plus the project settings the CLI reads."
order: 3
section: "Reference"
---

implock has no config file. You set it through command-line flags, one environment variable and the project files it already reads.

## Commands

```text
implock check [PROJECT]
implock generate [PROJECT] [--model "COMMAND"] [--prune] [--regen ID[,ID...]]
implock report --original FILE --generated FILE --method Type.Method
               [--seed N] [--runs N] [--fail-on-looser]
implock --help | --version
```

`PROJECT` is a directory or a `.csproj` file. The default is the current directory. A flag takes its value as the next argument (`--model "cmd"`). A flag the command does not know is refused with `unknown option '<flag>'`, so a typo is not ignored.

### `check`

Compiles the project in memory with the generator and prints each implock diagnostic as `<file>(<line>): error|warning IMPLnnn: <message>`. With no findings it prints `implock: N method(s) locked`. Exit 1 if there are errors. It has no flags.

### `generate`

Finds every `[Implement]` method that has no lock entry or a stale one, asks the model command for a body for each, and writes `implement.lock`. A body is accepted only if it parses as statements and the project still compiles with it (compile errors only; the spec's tests are not run). A refused body leaves the previous entry in place.

| Flag | Meaning |
|---|---|
| `--model "COMMAND"` | The model command for this run. It overrides `IMPLOCK_MODEL` and the default. |
| `--prune` | Remove lock entries whose method no longer exists. Prints `implock: pruned <id>` for each. |
| `--regen ID[,ID...]` | Regenerate the listed methods even when their lock entry is current. Ids are written as in `implement.lock`, separated by commas outside `<>`, `()` and `[]`. An empty list, or an id that names no `[Implement]` method, exits 2. |

Output lines: `implock: generated <id>`, `implock: refused <id>: <reason>`, `implock: nothing to generate`.

### `report`

Compares a hand-written method with a generated one. See [Compare bodies with report](report.md).

| Flag | Default | Meaning |
|---|---|---|
| `--original FILE` | required | The hand-written source file. |
| `--generated FILE` | required | The generated source file. |
| `--method Type.Method` | required | The method to compare, written `Namespace.Type.Method` when it has a namespace. |
| `--seed N` | `1` | Seed for the input draw. A non-negative whole number. |
| `--runs N` | `50` | Runs per input class. At least 1. |
| `--fail-on-looser` | off | Exit 1 if the generated body is looser than the original on any input class. |

### `--help` and `--version`

`--help` (also `-h` and `help`) prints the usage and exits 0. With no arguments at all, the usage goes to standard error and the exit code is 2. `--version` prints the tool version.

## The model command

`generate` runs one command per missing body. The prompt goes to its standard input and the body is read from its standard output. The command is chosen in this order:

1. `--model "COMMAND"`.
2. The `IMPLOCK_MODEL` environment variable.
3. `claude -p`.

The command string is split on whitespace, honouring single and double quotes. There is no shell: no pipes, no redirects, no `&&`, no environment-variable expansion. The first word is the program and the rest are its arguments. A command that needs a shell can be a script you point to.

The command must exit 0. It is stopped after 10 minutes. Standard error is kept and shown if the command fails.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | OK. |
| 1 | Findings: `check` found errors, `report --fail-on-looser` found looser input classes, or `generate` refused a body. |
| 2 | Usage error or failure: bad flags, missing project, model command could not run or failed, malformed lock, a type the CLI cannot resolve. |

## Settings the CLI reads from your project

`check` and `generate` compile the project in memory. They read:

- All `.cs` files in the project directory.
- The runtime's reference assemblies, and the compile assemblies of your NuGet packages listed in `obj/project.assets.json` when the project has been restored. The CLI never restores or downloads anything.
- `implement.lock` in the project directory.
- The compiler settings `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`, `WarningsAsErrors`, `WarningsNotAsErrors`, `NoWarn` and `WarningLevel`, from the unconditional property groups of the project file and its `Directory.Build.props` chain. `$(Property)` references are expanded. Conditions, imports and property functions are not evaluated.

What it does not see: project-to-project references, framework references beyond the runtime's own (such as ASP.NET Core) and a custom intermediate output path. See [Troubleshooting](troubleshooting.md).

## The `[Implement]` attribute

```csharp
[Implock.Implement("name: Call(1) == 2", "other: Call(0) == 0")]
public static partial int Call(int x);
```

The arguments are named tests as `"name: expression"` strings. They are part of the spec: they go into the spec hash and into the prompt, so changing one makes the lock entry stale. They are not run.
