---
title: "implock"
description: "Write a C# method signature and doc comment once; a model writes the body once, and a committed lock file keeps it."
order: 1
section: "Get started"
---

implock turns a C# method signature and its doc comment into a spec. A model writes the body one time. The body goes into a text file you review and commit, and your builds use that file. Builds never call a model.

## What it is

Two parts that work together:

- **A source generator.** A Roslyn incremental generator (a compiler plug-in that adds code at build time) in `src/Implock.Generator`. It reads `implement.lock` and emits the body of each method marked `[Implement]`. It never calls a model and has no network code.
- **A command line tool.** `implock`, a .NET tool in `src/Implock.Cli`, with three commands: `check` (is the lock complete and current), `generate` (ask a model for missing bodies) and `report` (compare a hand-written body with a generated one).

The idea in four steps:

1. You write a `partial` method with no body and mark it `[Implement]`. The signature, the XML doc comment and the optional named tests are the spec.
2. `implock generate` sends the spec to a model command you name, checks that the body parses and compiles, and writes it to `implement.lock`.
3. You review the lock diff in a pull request, like code, and commit it.
4. The build emits the body from the lock. If you change the spec, the lock entry goes stale and the build says so.

## Who it is for

You write C# and want model-written method bodies without trusting a model at every build. You want the answer kept in version control, the model used at one moment, and a diff you can read.

## What it is not

- Not a model client. There is no API client, no keys and no network code. The model is a command you name; implock pipes the prompt to its standard input and reads the body from its standard output.
- Not published to NuGet yet. You use it from a clone ([Quickstart](quickstart.md)).
- Not a test runner. `generate` checks that a body compiles; it does not run the tests in the spec. Compiling is not proof the body is right or safe, so review the lock diff.
- Not a proof tool. `report` is bounded differential fuzzing: no finding is not a proof.

## Where to go next

- [Quickstart](quickstart.md): build it, check the sample, add a body.
- [Configuration](configuration.md): every command, flag, environment variable and exit code.
- [Diagnostics](diagnostics.md): IMPL001 to IMPL004.
- [How it works](how-it-works.md): the spec hash, the lock format and what is sent to the model.
- [Compare bodies with report](report.md): find where a generated body is looser than yours.
- [Troubleshooting](troubleshooting.md): common failures, and how to report a problem.
