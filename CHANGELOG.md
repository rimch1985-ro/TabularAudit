# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

No version below has been tagged/published yet. `[0.1.0]` is prepared and ready for tag — the
date below is the preparation date, not a claim that the tag or GitHub Release already exists;
see the [release checklist](docs/release-checklist.md) for the remaining human sign-off steps.
Earlier subsections are kept for traceability, grouped by the internal alpha/beta/rc increment
each change landed in.

## [Unreleased]

## [0.1.0] - 2026-07-11

**Ready for tag.** First feature-complete MVP: CSV and Excel (`.xlsx`) validation against
declarative JSON rules, with a stable JSON report contract.

- CSV reader (streaming, via CsvHelper) and Excel `.xlsx` reader (via ClosedXML, in-memory —
  see [Known limitations](#known-limitations-v010) below), including `--sheet <name>` to select a worksheet.
- JSON rules loading (`schemaVersion`, `settings`, `rules`) and JSON report writing.
- Full v0.1 rule catalog (16 rules): `required_column`, `required`, `email`, `allowed_values`,
  `unique`, `unique_combination`, `date`, `min`, `max`, `min_length`, `max_length`, `regex`,
  `number`, `integer`, `decimal`, `boolean`.
- `--redact-values`: masks both the reported `value` and the finding `message` — no original
  cell value survives redaction in either field.
- Exit codes `0` (passed), `1` (failed — error-severity findings), `2` (technical/execution error).
- CI via GitHub Actions (restore/build/test on every push and PR).
- `docs/release-checklist.md` (pre-tag verification gates) and `docs/performance.md` (manual
  Excel benchmark methodology).
- `docs/errata/spec-v0.1-errata.md` (N-03): documents a factual correction to the frozen
  `TabularAudit-Spec-v0.1.md` (`es-NI` number formatting) without editing the frozen spec itself.

<a id="known-limitations-v010"></a>
#### Known limitations
- Excel (`.xlsx`) is read fully into memory by ClosedXML — there is no streaming path for Excel
  the way there is for CSV. See `docs/performance.md`; the spec's ~100k-row Excel target has not
  yet been benchmarked against a representative file and is not promised until it is.
- Legacy `.xls` is not supported (out of scope — `.csv`/`.xlsx` only).
- `--fail-on` (severity-based exit-code control) is out of scope for v0.1.0 — planned for Phase 3.
- No NuGet package and no self-contained binaries are published with this version; the tool is
  built from source only.

### [0.1.0-rc]

Pre-release hardening — no functional changes to the rule engine, readers, or report contract.

#### Added
- **CI via GitHub Actions** (`.github/workflows/ci.yml`, backlog TA-027): restore → build → test on every push and pull request, on the .NET 10 SDK (LTS — no preview channel needed), `ubuntu-latest`, Release configuration (verified locally to build with 0 warnings under `TreatWarningsAsErrors=true`). No NuGet publishing, no release automation, no secrets.
- Golden test fixture `tests/TabularAudit.GoldenTests/Fixtures/excel-basic-redacted/`: pins the `--redact-values` contract over Excel input at golden level (masked `value`, neutral `message`, no original cell value anywhere in the raw JSON — including values originating from typed cells).
- `docs/performance.md`: manual benchmark methodology for large Excel files. Documents ClosedXML's in-memory model, the generation/measurement procedure, and makes explicit that the spec's ~100k-row Excel target **must be validated against representative samples before being promised** — deliberately not a CI test, to keep the pipeline fast.
- `docs/release-checklist.md`: pre-tag verification steps, smoke commands, dependency/license table, and the manual release procedure. Tagging remains a human decision — nothing is automated.

#### Changed
- `README.md` / `README.es.md`: project status updated from the stale "Phase 0 complete / implementation next" to `v0.1.0-rc` (functional MVP code-complete, pre-release hardening, explicitly *not* released yet); Phase 1 marked ✅ in the roadmap table; "Contributions welcome once Phase 1 begins" unblocked. No full rewrite — the product description, CLI contract, and examples were already accurate.
- `docs/architecture.md`: the "suggested technical dependencies" table (written in Phase 0, before libraries were chosen) now documents the dependencies **as implemented**, with licenses: CsvHelper (MIT), ClosedXML (MIT), hand-rolled CLI parser, `System.Text.Json`, `Microsoft.Extensions.DependencyInjection` (MIT), xUnit/FluentAssertions 6.x.
- `docs/roadmap.md`: beta marked code-complete, RC hardening shown as the current step, TA-027 (GitHub Actions) marked done.

#### Removed
- `coverlet.collector` from all three test projects: no coverage configuration exists anywhere (no `.runsettings`, CI doesn't collect coverage), so the package was dead weight in every restore. Re-adding it is one line if coverage is ever wired up.

#### Dependency review
- `Microsoft.Extensions.DependencyInjection` in `TabularAudit.IntegrationTests` — previously flagged (incorrectly) as unused — is **required and stays**: the integration tests call `BuildServiceProvider()`/use `ServiceProvider`, which live in the full package, not in the `Abstractions` package that flows transitively from Infrastructure.

### [0.1.0-beta]

#### Added
- **Real Excel `.xlsx` reading** (`ExcelFileReader`, via ClosedXML — MIT licensed, no Microsoft Office or native dependency required). The stub is gone: `.xlsx` files now run through the exact same rule engine and report pipeline as CSV.
- `--sheet <name>` now actually selects the worksheet to validate; without it, the first sheet is read. Sheet lookup is case-insensitive, matching Excel's own semantics (Excel forbids two sheets whose names differ only by case, so the lookup can never be ambiguous); names with spaces work.
- A missing sheet is a clean technical error (exit code 2) whose message lists the sheets that *do* exist in the workbook.
- Corrupt, non-OOXML, or password-protected/encrypted `.xlsx` files fail as clean technical errors (exit code 2) — ClosedXML cannot open encrypted workbooks, which is exactly the desired behavior.
- An empty sheet, an empty header cell, or duplicate headers (under `settings.headers.caseSensitive`) are technical/structure errors (exit code 2): the tabular model would be ambiguous.
- **Formulas are never evaluated and macros never run** (FR-1.8): formula cells read only the cached value Excel stored at its last calculation (`CachedValue`); if no cached value exists, the cell is treated as empty. Verified empirically that ClosedXML's `Value`/`GetFormattedString` silently *evaluate* formulas when the cache is empty — those paths are deliberately avoided for formula cells.
- Typed cells render to text deterministically: numbers with `settings.culture` (so they round-trip through `CulturalParsing` in `number`/`min`/`max` rules), dates as ISO `yyyy-MM-dd` (plus ` HH:mm:ss` when a time component exists), booleans as Excel's visible `TRUE`/`FALSE`. Machine-locale display formats are deliberately not used — they would make results differ across machines.
- Golden test fixture `tests/TabularAudit.GoldenTests/Fixtures/excel-basic/`: the `input.xlsx` is generated at test time from code (deterministic, reviewable, no committed binary); `rules.json`/`expected-report.json` live on disk like every other fixture. Pins both the findings and the typed-cell text rendering.
- Integration coverage: default-sheet and `--sheet` reads, missing sheet, corrupt file, empty/duplicate headers, cached-formula vs no-cached-formula behavior, `--redact-values` over Excel, and an `.xlsx` clone of the official customers sample producing the same 4 findings as the CSV.

#### Changed
- `samples/customers.xlsx` (present since the scaffold) now validates for real: same 4 findings and exit code 1 as `samples/customers.csv`. CSV behavior is unchanged — no regression.

### [0.1.0-alpha.4]

#### Added
- `number` rule (`NumberRule`): value must parse as a number (integer or decimal) under `settings.culture` via `CulturalParsing`. Shares parsing with `decimal` — the two exist as separate rule ids because the schema declares them separately, not because their accepted values differ. Ignores empty values. Never rewrites the reported value; the original cell text is always what appears in the report.
- `decimal` rule (`DecimalRule`): same parsing as `number`. Whole numbers (`"10"`) are accepted — every integer is a valid decimal in numeric-type terms. Ignores empty values.
- `integer` rule (`IntegerRule`): value must parse as a whole number under `settings.culture`, thousands separators allowed. The culture's decimal separator is **never** accepted, not even as a trailing `.0` — `"10.0"` is rejected as not-an-integer even though it is mathematically whole. This is a deliberate simplicity/predictability decision over trying to detect "zero fractional part"; use `decimal`/`number` when a fractional representation of a whole number should be accepted.
- `boolean` rule (`BooleanRule`): deliberately **not** culture-aware — a fixed, documented, case-insensitive value set instead. Accepted as true: `true`, `1`, `yes`, `y`, `si`, `sí`. Accepted as false: `false`, `0`, `no`, `n`. Ignores empty values.
- `CulturalParsing.TryParseInteger`: new helper using `NumberStyles.AllowThousands` without `AllowDecimalPoint`, so it accepts `"1,234"` but rejects anything containing the culture's decimal separator — exactly the `integer` semantics above, verified against real .NET `NumberStyles` behavior before relying on it.
- Neutral redaction messages (H-06) for all four new rules: `number` → "Invalid number value.", `integer` → "Invalid integer value.", `decimal` → "Invalid decimal value.", `boolean` → "Invalid boolean value."
- Golden test fixtures `tests/TabularAudit.GoldenTests/Fixtures/type-rules/` and `type-rules-redacted/`: one valid row plus one isolated violation per rule (`number`/`integer`/`decimal`/`boolean`), including the redaction contract.

#### Fixed
- **N-01:** `README.md`, `README.es.md`, and `MinRule`'s XML doc comment previously implied .NET's `es-NI` culture parses `1.250,50`-style amounts (comma-decimal). Verified against real `CultureInfo.GetCultureInfo("es-NI")` data: it actually uses `.` as the decimal separator and `,` as the group separator, same as `en-US`. Wording corrected to state that separators follow .NET's actual `CultureInfo` data rather than an assumption about what a culture "should" use, in `README.md`, `README.es.md`, `MinRule.cs`, `docs/rules-schema.md`, and `docs/es/rules-schema.md`. The frozen `TabularAudit-Spec-v0.1.md` still contains the same stale example (§14, "Número con cultura es-NI") — left untouched since it is the frozen baseline, not editable here.
- **N-02:** `RuleEngine`'s class doc comment and an inline comment still listed `date`/`min`/`max`/... as unsupported (stale since alpha.3) and, after this increment, would have listed `number`/`integer`/`decimal`/`boolean` as the last unsupported cell types. Reworded to the generic, evergreen form: unknown rule types are ignored for forward compatibility until implemented, without naming specific rule ids that go stale every increment.

### [0.1.0-alpha.3]

#### Added
- `date` rule (`DateRule`): an explicit `format` is parsed with `DateTime.TryParseExact` against `CultureInfo.InvariantCulture` (unambiguous regardless of culture); without a `format`, the value is parsed against `settings.culture`. Ignores empty values.
- `min` / `max` rules (`MinRule`, `MaxRule`): numeric comparison against `rule.min`/`rule.max`; numbers are parsed using `settings.culture` (decimals included). A value that isn't a valid number for that culture is a **data finding**, not a technical error — the file is malformed, not the rule. Ignores empty values.
- `min_length` / `max_length` rules (`MinLengthRule`, `MaxLengthRule`): text length checks respecting `settings.values.trim`. Ignores empty values.
- `regex` rule (`RegexRule`): pattern match against `rule.pattern`. Every match runs under a 250ms timeout to rule out ReDoS from an author-supplied pattern; a timeout is a **technical error** (exit code 2), not a data finding — a misbehaving pattern is a rules-authoring problem, risky enough that silently downgrading it would hide the real issue. `email` remains deliberately regex-free.
- `CulturalParsing`: shared helper resolving `CultureInfo` from `settings.culture` and parsing decimals against it; an invalid culture is always a technical/execution error (exit code 2), used by `date` (when no `format` is given) and by `min`/`max`.
- A rule with no configured `min`, `max`, `minLength`, `maxLength`, or `pattern` — or a `regex` rule with an invalid pattern — is a technical/execution error (exit code 2), validated **before the input file is opened** via the new `IRuleEngine.ValidateRules(rules, settings)` step (also called internally by `ExecuteAsync`, so it's correct even for direct/standalone callers).
- Neutral redaction messages (H-06) for all six new rules: `date` → "Invalid date value.", `min` → "Value is below the minimum allowed.", `max` → "Value is above the maximum allowed.", `min_length` → "Value is shorter than the minimum length.", `max_length` → "Value is longer than the maximum length.", `regex` → "Value does not match the required pattern."
- Golden test fixture (`tests/TabularAudit.GoldenTests/Fixtures/numeric-and-length-rules/`) exercising `min`/`max`/`min_length`/`max_length`/`regex` together, one isolated violation per row.

#### Changed
- `samples/customers.csv` validated against `samples/customers-rules.json` now also fails `createdat-date` (`2026-13-40` — month 13 doesn't exist) on top of `unique` and `allowed_values`: **3 errors + 1 warning**, still `FAILED` / exit code `1`. `tests/TabularAudit.GoldenTests/Fixtures/customers/` and `customers-redacted/` updated to match.
- `IRuleEngine` gained `ValidateRules(rules, settings)`. This also fixes a latent resource-leak: previously, an eagerly-invalid rule (e.g. missing `allowed_values`.values) was only checked *after* the CSV file was already open inside `ExecuteAsync`, so the file handle leaked past the technical-error exit. Rule configuration is now validated before the file is ever opened.

#### Fixed
- Rule types are still silently skipped only if truly unimplemented — `number`, `integer`, `decimal`, `boolean` remain the only cell-rule types with no registered strategy (plus real Excel reading).

### [0.1.0-alpha.2]

#### Added
- `email` rule (`EmailRule`): practical, non-regex format check (single `@`, non-empty local/domain parts, domain contains a dot, no whitespace); ignores empty values (pair with `required` to make them errors).
- `allowed_values` rule (`AllowedValuesRule`): ordinal/case-sensitive catalog match; ignores empty values; a rule with no configured `values` catalog is a technical/execution error (exit code 2), not a data finding.
- `unique` rule (`UniqueEvaluator`): first occurrence is valid, every repeat is a finding; ordinal/case-sensitive comparison; empty values ignored; respects `settings.values.trim`.
- `unique_combination` rule (`UniqueCombinationEvaluator`): same duplicate semantics as `unique` over a composite key; a combination is ignored only when *every* column in it is empty; a rule referencing a column that doesn't exist in the dataset produces a structural finding (same treatment as `required_column`) instead of crashing or silently doing nothing.
- `EmptyValueChecker`: shared, case-insensitive `emptyValues` matching used by every rule that must ignore blank cells (`required`, `email`, `allowed_values`, `unique`, `unique_combination`).
- Golden test fixture (`tests/TabularAudit.GoldenTests/Fixtures/customers/`) pinning the full official `samples/customers.csv` + `samples/customers-rules.json` scenario, now that it produces real findings from `unique`, `email`, and `allowed_values`.
- Golden test fixture (`tests/TabularAudit.GoldenTests/Fixtures/customers-redacted/`) pinning the same scenario with `--redact-values` on, so the redaction contract (masked `value`, neutral `message`) cannot regress silently (H-06).

#### Changed
- `samples/customers.csv` validated against `samples/customers-rules.json` now returns `FAILED` / exit code `1` (previously `PASSED` / `0`, before `unique` and `allowed_values` existed): `customerid-unique` flags the repeated `CUST-00003`, and `status-catalog` flags `Status=Suspended`. `email-format` also fires (severity `warning`, so it does not affect the result on its own), and `createdat-date` (rule `date`) is still silently skipped as not yet implemented.
- `RuleEngine` now dispatches all five implemented rule types in a fully deterministic order: structural findings first, then row by row ascending, then in the rules JSON's declaration order within a row. Unimplemented rule types (`date`, `min`/`max`, `min_length`/`max_length`, `regex`, full types) are still silently skipped rather than breaking the run.
- `CompositeFileReader` renamed to `FileReaderSelector` and moved to `Infrastructure/Readers/` for a clearer name and location (cosmetic, no behavior change).

#### Fixed
- **H-01:** `CommandLineHandler` now has a catch-all `catch (Exception ex) when (ex is not OperationCanceledException)` mapping *any* unanticipated technical failure to exit code 2, so it can no longer escape unmapped. `ExcelFileReader`'s stub now throws `TabularAuditException` (a clean, expected technical error) instead of `NotImplementedException`.
- **H-04:** `settings.values.emptyValues` matching is now case-insensitive — `"NULL"`, `"null"`, and `"Null"` are all treated as the same empty marker, matching how enterprise CSV/Excel exports actually mix casing.
- **H-06:** `--redact-values` previously only masked `finding.value`, leaving the original cell value readable inside `finding.message` (e.g. `"Invalid email format ... : john.doe@"`, `"Duplicate value 'CUST-00003' ..."`, `"Value 'Suspended' is not in the allowed catalog."`). Every rule now builds a **neutral** message (no embedded cell value) when `redactValues` is true, and its normal detailed message otherwise. `required_column`'s message is unaffected — it names a *column*, never a cell value. `row`, `column`, `ruleId`, `severity`, and `id` are still reported in both modes for traceability.

### [0.1.0-alpha]

#### Added
- Real CSV reading (`CsvFileReader`, via CsvHelper) respecting `settings.csv.delimiter`/`encoding`, `settings.headers.trim`/`caseSensitive`, and `settings.values.trim`.
- Real JSON rules loading (`JsonRuleLoader`): validates `schemaVersion == "0.1"`, a non-empty `rules` array, and that every rule has `id` + `rule` (severity defaults to `error`); rejects malformed rules files as technical errors (exit code 2).
- Minimal rule engine (`RuleEngine` + `RequiredColumnEvaluator` + `RequiredRule`) supporting `required_column` and `required`, wired via the Strategy + Factory pattern described in the architecture doc.
- Real JSON report writer (`JsonReportWriter`) serializing the full report schema (`tool`/`version`/`schemaVersion`/`generatedAt`/`input`/`summary`/`findings`), including `--redact-values` masking of finding values.
- `ValidateTabularFileUseCase` now runs the full CSV + rules + report pipeline end to end instead of throwing `NotImplementedException`.
- CLI exit codes now reflect the real result: `0` (PASSED), `1` (FAILED — error-severity findings), `2` (technical/execution error), plus a console summary.
- First real golden test fixture (`tests/TabularAudit.GoldenTests/Fixtures/basic-required/`): `input.csv` + `rules.json` → `expected-report.json`, comparing normalized JSON (timestamp and file paths excluded).

### Scaffold (pre-alpha)

#### Added
- Repository skeleton: layered solution (`Domain`, `Application`, `Infrastructure`, `Cli`) and test projects (`UnitTests`, `IntegrationTests`, `GoldenTests`) targeting `net10.0`.
- Domain contracts for the rules/report schema (`AuditRule`, `AuditFinding`, `AuditReport`, `Severity`, `AuditSettings`, `ColumnDefinition`, `TabularRow`, `ValidationResult`).
- Application abstractions (`IFileReader`, `IRuleLoader`, `IReportWriter`, `IRuleEngine`, `IValidationRule`) and composition-root wiring (`AddApplication`, `AddInfrastructure`).
- `docs/architecture.md`, `docs/rules-schema.md`, `docs/roadmap.md` (English) and Spanish translations under `docs/es/`.
- Runnable samples: `samples/customers.csv`, `samples/customers.xlsx`, `samples/customers-rules.json`.
- Project governance files: `LICENSE` (MIT), `CONTRIBUTING.md`, `CODE_OF_CONDUCT.md`, `.editorconfig`, `.gitignore`.

### Dependencies
- Added `CsvHelper` (MIT) to `TabularAudit.Infrastructure` for streaming, quote-aware CSV parsing — hand-rolled delimiter splitting would silently break on quoted fields containing the delimiter or newlines, which conflicts with the frozen spec's streaming/reliability requirements.

## [0.1] - 2026-07-07

### Added
- Product & Technical Specification v0.1 (Phase 0 — Definition), frozen as the normative baseline for implementation.
- `README.md` (English) and `README.es.md` (Spanish).
