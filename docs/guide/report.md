---
title: "Compare bodies with report"
description: "Use implock report to find the inputs where a generated method accepts what your hand-written one rejects."
order: 6
section: "Guides"
---

`implock report` answers one question: where is the generated body looser than the one you wrote? "Looser" means the original throws for an input and the generated body returns a value. Those are the places the model dropped a check.

It is bounded differential fuzzing: it feeds both methods the same inputs and compares what they do. A clean report is not a proof.

## Run it on the sample

The repo has a pair in `samples/report`: a hand-written `Slug` method that rejects empty and whitespace-only titles, and a generated one.

```bash
dotnet run --project src/Implock.Cli -- report \
  --original samples/report/Original.cs \
  --generated samples/report/Generated.cs \
  --method ReportSample.Slugs.Slug
```

Both files are compiled in memory, and both methods are run on inputs from the same draw.

## Read the output

It prints a table with a row for each input class where the generated body is looser, then four counts:

```text
| input class | runs | generated looser | original throws | example |
|---|---|---|---|---|
...

input classes explored: <n>
generated looser: <n> input classes
generated stricter: <n> input classes
values differ: <n> input classes
```

- An input class is one combination of a kind of value for each parameter (empty, whitespace, small, large, negative and so on).
- `generated stricter`: the generated body throws where the original returns a value.
- `values differ`: both return, with different values.
- The `example` column shows one input and what each method did.

The repo's README records, for the sample pair, 3 looser input classes out of 48.

## Options

| Flag | Default | Meaning |
|---|---|---|
| `--seed N` | `1` | Fixes the random draw, so a run can be repeated. |
| `--runs N` | `50` | Inputs drawn per input class. |
| `--fail-on-looser` | off | Exit 1 when any input class is looser. Use it in CI. |

## Limits

- The method must be public, static and non-generic, and each file must hold exactly one such method of that name. Parameters must be `string`, `int`, `long`, `double`, `bool` or `char`.
- The number of input class combinations is capped at 5000. Beyond that the command stops with `too many input classes`.
- Fuzzing finds only what the input classes and the seed reach.
- `report` loads and runs the two files. Use it only on code you trust, the same as building it.
