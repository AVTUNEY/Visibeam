# Visibeam.Architecture.Tests

**Purpose.** Enforces what `CLAUDE.md` and `docs/CODING.md` can express as a check.

| Rule | Where |
|---|---|
| Allowed project references, no ASP.NET Core in libraries | `DependencyRulesTests`, `AllowedDependencies` |
| No comments in C#, Razor, CSS, TypeScript, SQL, shell, YAML and project files | `CodeRulesTests`, `SourceFile`, `MarkupFile` |
| One top-level type per file, methods at most 40 lines | `CodeRulesTests` |
| `TimeProvider` instead of the system clock, no mutable static fields | `CodeRulesTests` |

File lengths are checked by `scripts/check-file-sizes.sh`, the inventory by `scripts/check-parity.sh`.

**Invariants.** C# is read with Roslyn, so strings never count as comments. Other files are scanned line by line. Add a new project to
`AllowedDependencies` before creating it.
