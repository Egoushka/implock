---
title: "Quickstart"
description: "Build implock from a clone, check the sample lock, then add a spec to your own project and generate its body."
order: 2
section: "Get started"
---

This page builds implock, checks the sample project, and shows how to use it in your own project.

## Prerequisites

- The .NET SDK `10.0.100` or newer. The repo's `global.json` pins `10.0.100` and rolls forward to a later feature band. All projects target `net10.0`.
- `git`.
- For `generate`: a model command that reads a prompt on standard input and prints a method body on standard output. The default is `claude -p`. Any command with that shape works.

## Install

implock is not on NuGet yet. Clone it and build:

```bash
git clone https://github.com/Egoushka/implock && cd implock
dotnet build -c Release
```

Run the tool from the clone with `dotnet run`. Everything after the `--` goes to implock:

```bash
dotnet run --project src/Implock.Cli -- --help
```

`dotnet pack src/Implock.Cli -c Release -o artifacts` builds the same tool as a package (tool command `implock`, package id `Implock.Cli`). Installing it from that folder with `dotnet tool install` is standard .NET but is not verified here.

## First run: check the sample

The repo ships `samples/Implock.Sample`, a project with two specs and a committed lock.

```bash
dotnet run --project src/Implock.Cli -- check samples/Implock.Sample
dotnet run --project samples/Implock.Sample
```

## How you know it worked

`check` prints a count and exits 0:

```text
implock: 2 method(s) locked
```

The second command builds the sample and runs the bodies the generator emitted from `samples/Implock.Sample/implement.lock`. The sample bodies came from a scripted stand-in command, not a real model.

On any problem, `check` prints lines like `<file>(<line>): error IMPL001: ...` and exits 1. See [Diagnostics](diagnostics.md).

## Use it in your own project

1. Reference the generator as an analyzer and add the lock as an additional file. This is what the sample's project file does (the path is the one from the sample; point it at your clone):

   ```xml
   <ItemGroup>
     <ProjectReference Include="../../src/Implock.Generator/Implock.Generator.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
     <AdditionalFiles Include="implement.lock" />
   </ItemGroup>
   ```

2. Write a spec. A bodiless `partial` method marked `[Implock.Implement(...)]`, with a doc comment. The attribute arguments are optional named tests in the form `"name: expression"`:

   ```csharp
   /// <summary>Counts the words in the text. Words are separated by one or more spaces.</summary>
   [Implock.Implement("counts: WordCount(\"a  b c\") == 3", "empty: WordCount(\"\") == 0")]
   public static partial int WordCount(string text);
   ```

   The generator adds the `Implock.ImplementAttribute` type to your compilation, so there is nothing else to install.

3. Build. With no lock entry the build fails with `IMPL001`. That is the signal to generate.

4. Generate the body, with the model command of your choice:

   ```bash
   dotnet run --project src/Implock.Cli -- generate path/to/your/project --model "your-command"
   ```

   The command prints `implock: generated <method id>` for each body it wrote. Open `implement.lock` and review it.

5. Run `check` on the project and build again. Commit the lock with your code.

Details of every flag are in [Configuration](configuration.md).
