---
title: "How it works"
description: "The spec hash, the lock file format, what implock sends to the model, and what it checks before it keeps a body."
order: 5
section: "Concepts"
---

## The loop

```text
partial method + [Implement] + doc comment
        |
   spec hash  --- matches the lock entry? --- yes --> generator emits the body (no model)
        |                                      no
        |                                       v
        |                          build error IMPL001 or IMPL002
        |                                       v
        |                            implock generate --> your model command --> implement.lock
```

The generator reads `implement.lock` from the project's `AdditionalFiles`, keyed by method id and spec hash. It never reads a model. The CLI is the only place a model is called.

## The spec and its hash

A spec is a bodiless `partial` method marked `[Implock.Implement(...)]`. Its signature, its XML doc comment and the attribute arguments (the named tests) are hashed with SHA-256, after normalising. Change any of them and the entry no longer matches: the build reports `IMPL002` and `generate` writes a new body. The hash is the same whether or not doc comments are parsed (MSBuild without `/doc` reads `///` as a plain comment).

The hash does not include the type outlines that are added to the prompt, so a change in a neighbouring type does not make an entry stale.

## The lock file

`implement.lock` is plain text, deterministic and sorted, so a pull request diff reads like code. It starts with the header `implock 1`, then one block per method:

```text
implock 1

@@ method Implock.Sample.Text.WordCount(string)
@@ spec 5877fef9b4b0e1af1609a93df7de18e05e421ea09a200486a63a1f52411daaa1
| return text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
```

Entries are sorted by method id with ordinal comparison, lines end in LF, body lines start with `| ` (an empty body line is `|`), and there is one blank line between blocks. Nothing depends on the clock, the machine or the model. A change to the format or to the hash inputs makes every existing lock stale. The reasoning is in [the ADR](../adr/0001-lock-format.md).

## What `generate` sends to the model

The prompt carries the spec only:

- the namespace and the enclosing type headers;
- the doc comment and the method signature;
- the named tests;
- signature-only outlines (no bodies) of the containing type's other members, of the project types used in the method's signature, and one level deeper, of the project types those outlines name. At most 12 are listed, and a closing line counts the rest.

It never sends environment variables, files outside the project, or the locks of other projects. Where the prompt goes is your choice, because the model is a command you name. Read [the threat model](../../THREAT-MODEL.md) before you point it at a hosted model with private code.

## What `generate` checks before it keeps a body

1. The model command exits 0 and prints something. Code fences are stripped from its output.
2. The text parses as statements and does not close the method early, and has no preprocessor directive.
3. The generator runs again over the new entry, and the generated file must compile with no errors. Only compile errors count, so a warning that your build turns into an error is refused and a plain warning is kept.

A refused body is reported as `implock: refused <id>: <reason>` and the previous entry stays. The checks are not a proof that the body is right or safe: review the lock diff.

## Limits

- Project loading reads the `.cs` files in one directory. Project-to-project references, framework references beyond the runtime's own (such as ASP.NET Core) and a custom intermediate output path are not seen, so a spec whose signature uses such a type cannot be locked.
- `report` handles static, non-generic methods whose parameters are `string`, `int`, `long`, `double`, `bool` or `char` ([Compare bodies with report](report.md)).
- The sample bodies in `samples/Implock.Sample/implement.lock` came from a scripted stand-in command, not a real model.

For the contract the repo keeps (public surface, exit codes, what must stay deterministic), read [CLAUDE.md](../../CLAUDE.md).
