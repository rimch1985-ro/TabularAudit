# Release checklist — TabularAudit

**Target version:** `v0.1.0` (first public release; feature-complete and hardened, untagged).
Nothing in this checklist is automated — every step below is run and signed off by a maintainer.

## 1. Verification gates (all must pass before tagging)

### Build & tests

```bash
dotnet restore
dotnet build --configuration Release        # must end with 0 warnings, 0 errors (TreatWarningsAsErrors=true)
dotnet test  --no-build --configuration Release   # all three suites: Unit, Integration, Golden
```

- [ ] GitHub Actions CI is green on the commit being tagged.

### Smoke tests (run from the repo root)

```bash
# CSV — expect FAILED / exit code 1 with exactly 4 findings (unique, email warning, allowed_values, date):
dotnet run --project src/TabularAudit.Cli -- validate samples/customers.csv --rules samples/customers-rules.json --output ./out/customers-report.json

# CSV redacted — expect the same result, and NONE of these strings anywhere in the raw JSON:
# "john.doe@", "CUST-00003", "Suspended", "2026-13-40"
dotnet run --project src/TabularAudit.Cli -- validate samples/customers.csv --rules samples/customers-rules.json --output ./out/customers-redacted-report.json --redact-values

# Excel — expect the SAME 4 findings as CSV / exit code 1:
dotnet run --project src/TabularAudit.Cli -- validate samples/customers.xlsx --rules samples/customers-rules.json --output ./out/excel-report.json

# Excel named sheet — same result:
dotnet run --project src/TabularAudit.Cli -- validate samples/customers.xlsx --rules samples/customers-rules.json --sheet Customers --output ./out/excel-sheet-report.json

# Excel missing sheet — expect exit code 2 and a one-line message listing available sheets:
dotnet run --project src/TabularAudit.Cli -- validate samples/customers.xlsx --rules samples/customers-rules.json --sheet NoExiste
```

### Contract & scope greps (all must come back empty)

```bash
grep -R "requiredColumns" src tests samples   # "everything is a rule" — no separate block
grep -R "fail-on" src tests                   # --fail-on is Phase 3, not MVP
grep -RI "NotImplementedException" src        # no stubs left in the product code
```

### Docs & content

- [ ] `CHANGELOG.md` — move the shipped sections out of `[Unreleased]` into a dated `## [0.1.0]` entry.
- [ ] `README.md` / `README.es.md` — status paragraph matches reality (update "no tag yet" wording *after* tagging); commands verified against `samples/`.
- [ ] `docs/roadmap.md` — release status rows updated.
- [ ] `TabularAudit-Spec-v0.1.md` untouched; `docs/errata/spec-v0.1-errata.md` current.
- [ ] `samples/` contain only fictitious data (names/emails are invented; verify no real personal data slipped in).
- [ ] No secrets, tokens, or machine-specific paths anywhere in the repo (`grep -RiE "password|secret|token|apikey" src tests samples docs` and review hits).

## 2. Dependency & license review

| Package | Project(s) | License | Status |
| --- | --- | --- | --- |
| CsvHelper 33.x | Infrastructure | MIT / Apache-2.0 dual | ✅ permissive |
| ClosedXML 0.105.x | Infrastructure | MIT | ✅ permissive |
| Microsoft.Extensions.DependencyInjection(.Abstractions) 10.x | Cli, Application, Infrastructure, IntegrationTests | MIT | ✅ permissive |
| xUnit 2.9.x + runner | test projects | Apache-2.0 | ✅ permissive |
| FluentAssertions **6.12.x** | test projects | Apache-2.0 | ✅ — **do not upgrade to 7+** without a license review (licensing changed) |
| Microsoft.NET.Test.Sdk | test projects | MIT | ✅ permissive |

- [ ] `LICENSE` (MIT), `CONTRIBUTING.md`, `CODE_OF_CONDUCT.md` present and current.
- [ ] Re-run `dotnet list package` and confirm no new dependencies appeared since this table was written.

## 3. Release decision

- [ ] External RC review (Cowork) approved.
- [ ] Maintainer explicitly approves creating the tag. **Do not tag as part of routine automation.**

## 4. Manual release procedure (only after §1–§3 are all checked)

1. Update `CHANGELOG.md` (`[Unreleased]` → `[0.1.0] - YYYY-MM-DD`) and the README status paragraphs; commit.
2. Tag: `git tag -a v0.1.0 -m "TabularAudit v0.1.0 — first public MVP (CSV + Excel .xlsx validation)"`.
3. Push the tag: `git push origin v0.1.0`.
4. Create the GitHub Release manually from the tag, pasting the `0.1.0` CHANGELOG section as release notes.
5. (Optional, per spec §16) Attach self-contained binaries for Windows/Linux/macOS built with
   `dotnet publish src/TabularAudit.Cli -c Release -r <rid> --self-contained` — verify each binary
   runs the CSV smoke test before attaching.
6. **Not in scope for v0.1.0:** NuGet publishing (explicitly a non-goal until Phase 4).

## 5. Post-release

- [ ] Verify the release page renders correctly and samples/instructions work from a fresh clone.
- [ ] Open follow-up issues for anything deferred (see `docs/roadmap.md` Phase 3+ and the pending list in the latest implementation report).
