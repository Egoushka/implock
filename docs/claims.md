# Claims and measurements

This file lists measurable claims made in the README. Each claim has a command or source file, a last recorded date, and the recorded result. Do not add a numeric threshold as a policy gate here; record what was observed.

## Automated test cases

- **Claim:** 93 automated test cases in `tests/` (73 in `tests/Implock.Cli.Tests`, 20 in `tests/Implock.Generator.Tests`), counted as `[Fact]` and `[Theory]` attributes.
- **Command:** `grep -R "^\s*\[(Fact\|Theory)\]" tests | wc -l` and the same per test project.
- **Last recorded:** 2026-12-26.
- **Recorded result:** 93 total (73 + 20). `dotnet test -c Release` runs them as 113 tests (theory cases expand): 113 passed, 0 failed.
- **Not measured:** assertions and coverage.

## Report finds looser input classes on the sample pair

- **Claim:** `implock report` finds 3 looser input classes out of 48 explored for the included sample pair.
- **Command:** `dotnet run --project src/Implock.Cli -- report --original samples/report/Original.cs --generated samples/report/Generated.cs --method ReportSample.Slugs.Slug`
- **Last recorded:** 2026-12-26.
- **Recorded result:** `input classes explored: 48`, `generated looser: 3 input classes`, `generated stricter: 0 input classes`, `values differ: 0 input classes`.
- **Source files:** `samples/report/Original.cs`, `samples/report/Generated.cs`.
- **Not measured:** other sample pairs.

## Identical pair reports no looser classes

- **Claim:** comparing an identical pair reports 0 looser input classes.
- **Source:** `tests/Implock.Cli.Tests/ReportTests.cs`, test `Reports_zero_for_an_identical_pair`.
- **Last recorded:** 2026-12-26, passed in `dotnet test -c Release`.

## Sample lock is complete

- **Claim:** the sample project has 2 locked methods and `implock check` reports them as locked.
- **Command:** `dotnet run --project src/Implock.Cli -- check samples/Implock.Sample`
- **Source files:** `samples/Implock.Sample/Text.cs` (2 `[Implement]` methods), `samples/Implock.Sample/implement.lock` (2 entries).
- **Last recorded:** 2026-12-26.
- **Recorded result:** `implock: 2 method(s) locked`.
