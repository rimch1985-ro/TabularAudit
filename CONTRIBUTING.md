# Contributing to TabularAudit

Thanks for your interest in contributing! TabularAudit is in **Phase 1 (Functional MVP)** — contributions are welcome, especially against the backlog in [docs/roadmap.md](docs/roadmap.md).

Please also read our [Code of Conduct](CODE_OF_CONDUCT.md).

## Ground rules

- The [Product & Technical Specification v0.1](TabularAudit-Spec-v0.1.md) is the normative baseline. Changes to the CLI contract, rules schema, or report schema should reference it explicitly.
- Follow the layered architecture described in [docs/architecture.md](docs/architecture.md): `Domain` has no dependencies; `Application` defines abstractions; `Infrastructure` implements them; `Cli` is the composition root only.
- Data is never modified by TabularAudit — it detects and reports, it does not transform the source file.

## Development setup

**Requirements:** [.NET 10 SDK](https://dotnet.microsoft.com/) (LTS).

```bash
git clone https://github.com/<your-org>/TabularAudit.git
cd TabularAudit
dotnet build
dotnet test
```

## Adding a validation rule

1. Implement `IValidationRule` in `src/TabularAudit.Application/Rules`.
2. Register it by its `ruleId` in the rule factory.
3. Add unit tests in `tests/TabularAudit.UnitTests` and, if it affects the report contract, a golden test in `tests/TabularAudit.GoldenTests`.
4. Document the rule in [docs/rules-schema.md](docs/rules-schema.md).

Do not touch the CLI or the engine core to add a rule — that is the point of the Strategy + Factory design.

## Pull requests

- Keep PRs focused on a single change (one rule, one bug fix, one doc update).
- Ensure `dotnet build` and `dotnet test` pass locally before opening a PR.
- Describe the "why" in the PR description, not just the "what".
- Link the relevant backlog item (e.g. `TA-012`) when applicable.

## Reporting issues

Use the issue templates once available. Include: TabularAudit version, OS, the `--rules` file (redact sensitive values), and the command that produced the unexpected result.
