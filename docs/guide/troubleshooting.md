---
title: "Troubleshooting"
description: "Fix the implock failures people hit: stale or missing lock entries, model command errors, unresolved types, and how to report a problem."
order: 7
section: "Project"
---

Each heading is what you see. Messages are quoted from the code.

## error IMPL001: No implement.lock entry for '<id>'

A method is marked `[Implement]` and the lock has no entry for it. Run `implock generate <project> --model "your-command"`, review `implement.lock` and commit it.

## error IMPL002: The implement.lock entry for '<id>' is stale

You changed the signature, the doc comment or a named test since the body was written. The old body may no longer fit the spec, so the build stops. Run `implock generate`. To rewrite a body that is still current, use `--regen <id>`.

## warning IMPL003: matches no [Implement] method

You renamed or removed a method and its lock entry remains. Run `implock generate --prune`.

## error IMPL004: implement.lock is malformed

The lock could not be parsed. The text after the colon says where. Restore the file from version control, or delete the broken entry and run `generate`. Do not hand-edit bodies: the lock is meant to come from `generate`. Other `IMPL004` messages are in [Diagnostics](diagnostics.md).

## implock: refused <id>: the model command failed.

The model command exited with a non-zero code. The message ends with what the command wrote to standard error. Run the command by hand with a prompt on stdin to see the cause. Also check:

- The default command is `claude -p`. If it is not installed or not signed in, pass `--model` or set `IMPLOCK_MODEL`.
- The command is split on whitespace and quotes, and run without a shell. Pipes, redirects and `$VARIABLES` do not work in it. Put them in a script and name the script.

## cannot start the model command '<program>'

The first word of the model command is not a program the system can start. Check the spelling and that it is on `PATH`.

## the model command timed out

The command ran for more than 10 minutes and was stopped. Use a faster command or a smaller spec.

## the model command is empty

`--model` or `IMPLOCK_MODEL` holds only spaces. Set a real command.

## implock: refused <id>: the model returned no body.

The model printed nothing usable. Run `generate` again, or read what your command prints for a prompt.

## refused: the body does not parse / is not a block / contains a preprocessor directive / closes the method early

The model's text is not a method body made of statements. The body must be statements only: no method declaration around it, no text after it, no `#if` or `#region`. Run `generate` again, or tighten the doc comment so the model returns statements only. The previous entry is kept, so nothing is lost.

## refused: the body does not compile

The body parses, but the project does not compile with it. The message lists the compiler errors. Common causes are a type the body uses that the project does not reference, or a warning your project turns into an error (`TreatWarningsAsErrors`). Add the missing information to the doc comment and run `generate --regen <id>`.

## cannot lock <id>: the type '<type>' does not resolve here.

The CLI sees the `.cs` files in one directory, the runtime libraries and the restored NuGet packages. It does not see other projects, or framework references such as ASP.NET Core. `generate` refuses the spec and exits 2. If the message adds a restore hint, run `dotnet restore` on the project and try again. If a type comes from another project or a framework, move the spec to a method whose signature uses only types the CLI can see.

## No obj/project.assets.json was found, so NuGet packages are not referenced.

You have not restored the project. Run `dotnet restore` in the project, then `generate` again. The CLI never restores or downloads anything. A related message says some package assemblies are listed in `obj/project.assets.json` but are not on disk: restore again.

## implock: project not found: <path>

The `PROJECT` argument is not a directory or a `.csproj` file that exists.

## implock: unknown option '<flag>' / '<flag>' needs a value / unknown command '<name>'

A typo in a flag or command. Run `implock --help`.

## implock: --regen names no [Implement] method: <id>

The id in `--regen` is not the id of a current `[Implement]` method. Copy it exactly from `implement.lock` (the line after `@@ method `, such as `Implock.Sample.Text.WordCount(string)`).

## report: expected one public static method <name> in the <role> file, found <n>

`report` needs exactly one public, static method with that name in each file. Other `report` errors: `--method must look like Namespace.Type.Method`, `generic methods are not supported`, `parameter '<name>' has unsupported type <type>` (use `string`, `int`, `long`, `double`, `bool` or `char`), `too many input classes (<n>; the limit is 5000)`, `file not found: <path>`.

## The tool is not on NuGet

implock is not published yet. Use it from a clone ([Quickstart](quickstart.md)).

## Report a problem

Open an issue at [github.com/Egoushka/implock/issues/new/choose](https://github.com/Egoushka/implock/issues/new/choose). The repo has no issue forms, so open a blank issue. Include:

- the version (`implock --version`) or the commit of your clone;
- your OS and the output of `dotnet --version`;
- the command you ran, and the full output, including the exit code;
- a small spec that shows the problem, with any private code removed;
- the model command you used, without keys or tokens.

Never paste a secret into an issue. For a security problem, read [the threat model](../../THREAT-MODEL.md) first.
