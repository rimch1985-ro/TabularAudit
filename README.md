# TabularAudit

> **Validate your tabular data before it breaks your business process.**

**TabularAudit** is an open-source command-line tool that validates tabular files — **CSV and Excel (`.xlsx`)** — *before* they are imported into enterprise systems, databases, or financial processes. Validation is driven by external, configurable rules (**JSON** in the MVP), not by embedded code.

Built with **C# and .NET 10 LTS** (`net10.0`).

> 🌐 **Language:** This README is the primary (English) version. A Spanish translation is available at **[README.es.md](README.es.md)**.

> ⚠️ **Project status:** `v0.1.0` — **feature-complete and ready for tag**: CSV and Excel `.xlsx` validation, the full v0.1 rule catalog, `--sheet`, `--redact-values` (masks both `value` and `message`), exit codes `0/1/2`, and CI via GitHub Actions. All build/test/smoke validations pass; see [docs/release-notes/v0.1.0.md](docs/release-notes/v0.1.0.md). **No git tag or GitHub Release has been published yet** (NuGet and GitHub Releases pending — see [docs/release-checklist.md](docs/release-checklist.md)). The [Product & Technical Specification v0.1](TabularAudit-Spec-v0.1.md) remains the frozen normative baseline (see [docs/errata](docs/errata/spec-v0.1-errata.md) for one documented erratum).

---

## Table of Contents

- [Why TabularAudit](#why-tabularaudit)
- [The Problem](#the-problem)
- [Features](#features)
- [Installation](#installation)
- [Usage](#usage)
- [Rules Example](#rules-example)
- [Output Example](#output-example)
- [Exit Codes](#exit-codes)
- [Architecture](#architecture)
- [Roadmap](#roadmap)
- [Project Status](#project-status)
- [Contributing](#contributing)
- [License](#license)

---

## Why TabularAudit

In real-world operations, data rarely arrives clean. Before a file enters a system, it usually passes through human hands or fragile integrations between heterogeneous systems. The result: files that fail halfway through import, corrupt data that silently contaminates reports and reconciliations, manual rework, and financial/regulatory risk when the data drives credit, payments, inventory, or accounting.

TabularAudit is a reliable, auditable, automatable checkpoint that runs **before** you load data into an ERP, CRM, data warehouse, or transactional database.

**Design principles:**

- **Separation of concerns** — layered / Clean Architecture, dependencies pointing toward the domain.
- **Extensible rule engine** — adding a rule does not require rewriting the core.
- **Human- and machine-readable output** — console summary + JSON report for CI/CD pipelines.
- **100% local processing** — your data is never sent to external services.
- **Understandable in under two minutes.**

---

## The Problem

Files headed for import routinely contain errors that are only discovered when it is already too late:

- Missing, renamed, or reordered columns.
- Empty required fields (e.g., a `CustomerId` with no value).
- Wrong types: mixed date formats, locale-specific number separators, text where a number is expected.
- Out-of-catalog values (`Status = Suspended` when only `Active`, `Inactive`, `Blocked` are allowed).
- Duplicates in keys that should be unique.
- Range violations (negative amounts, impossible future dates, out-of-bounds quantities).

A regional aggravator (Nicaragua, Guatemala, Latin America) is the **cultural heterogeneity of data**: the same amount can arrive as `1,250.50`, `1.250,50`, or `Q1,250.50`, and a date as `07/05/2026` or `2026-05-07`. A serious validator must understand regional culture instead of assuming a single format — TabularAudit does this through its `settings` block.

Today this is handled with ad-hoc scripts, fragile macros, or manual reviews. There isn't enough lightweight, portable, configurable tooling aimed at validating *before* importing. TabularAudit fills exactly that gap.

---

## Features

| Area          | Capability (MVP)                                                      |
| ------------- | -------------------------------------------------------------------- |
| Input         | Read CSV (configurable delimiter / encoding)                         |
| Input         | Read Excel `.xlsx` (selectable sheet)                                |
| Rules         | Load rules from JSON with `schemaVersion`                            |
| Settings      | Culture, headers, empty values, and CSV options                      |
| Structure     | Validate required columns (`required_column`)                        |
| Data          | Validate required fields (`required`)                                |
| Types         | text, number, integer, decimal, date, boolean                        |
| Values        | Validate allowed values (`allowed_values`)                           |
| Numbers       | Validate minimums and maximums (`min` / `max`)                       |
| Duplicates    | Detect duplicates by column or combination                           |
| Severity      | Classify findings: `error`, `warning`, `info`                        |
| Output        | Console summary + JSON report                                        |
| Exit codes    | `0` / `1` / `2`                                                      |
| Privacy       | `--redact-values` masks sensitive values as `***REDACTED***`         |
| QA            | Unit tests + golden file tests + runnable samples                    |

Data is **never** modified — TabularAudit detects and reports, it does not transform the source.

---

## Installation

> These instructions apply to `v0.1.0`. Until the first tagged release is published, the tool is built from source (below) — the samples in this README work today.

**Requirements:** [.NET 10 SDK](https://dotnet.microsoft.com/) (LTS).

**Build from source:**

```bash
git clone https://github.com/rimch1985-ro/TabularAudit.git
cd TabularAudit
dotnet build
dotnet run --project src/TabularAudit.Cli -- validate customers.csv --rules customers-rules.json
```

**Self-contained binaries** for Windows, Linux, and macOS will be published on GitHub Releases starting with `v0.1.0`.

---

## Usage

```bash
tabular-audit validate <file> --rules <rules-file> [options]
```

| Option                    | Required | Description                                       |
| ------------------------- | -------- | ------------------------------------------------- |
| `<file>`                  | Yes      | Path to the file to validate (`.csv` or `.xlsx`)  |
| `--rules <path>`          | Yes      | Path to the JSON rules file                       |
| `--output <path>`         | No       | Path for the JSON report (default `./reports/…`)  |
| `--format <console\|json>`| No       | Output format (default: both)                     |
| `--sheet <name>`          | No       | Excel sheet name (default: first sheet)           |
| `--redact-values`         | No       | Mask sensitive values in the report               |
| `--help`                  | No       | Show command help                                 |

**Examples:**

```bash
tabular-audit validate customers.xlsx --rules customers-rules.json
tabular-audit validate customers.csv  --rules customers-rules.json --output ./out/report.json
tabular-audit validate payments.csv   --rules payments-rules.json --redact-values
tabular-audit validate --help
```

---

## Rules Example

Everything is a rule. There is no separate `requiredColumns` block — a column's mandatory presence is expressed as a `required_column` rule. Each rule carries a stable `id` (for traceability) and a `severity`. The `settings` block declares regional culture and format.

```json
{
  "schemaVersion": "0.1",
  "dataset": "Customers",
  "settings": {
    "culture": "es-NI",
    "headers": { "trim": true, "caseSensitive": false },
    "values":  { "trim": true, "emptyValues": ["", "NULL", "N/A", "-"] },
    "csv":     { "delimiter": ",", "encoding": "utf-8" }
  },
  "rules": [
    { "id": "customerid-column",   "rule": "required_column", "column": "CustomerId", "severity": "error" },
    { "id": "email-column",        "rule": "required_column", "column": "Email",      "severity": "error" },
    { "id": "customerid-required", "rule": "required",        "column": "CustomerId", "severity": "error" },
    { "id": "customerid-unique",   "rule": "unique",          "column": "CustomerId", "severity": "error" },
    { "id": "email-format",        "rule": "email",           "column": "Email",      "severity": "warning" },
    { "id": "status-catalog",      "rule": "allowed_values",  "column": "Status",
      "values": ["Active", "Inactive", "Blocked"], "severity": "error" },
    { "id": "createdat-date",      "rule": "date",            "column": "CreatedAt",
      "format": "yyyy-MM-dd", "severity": "error" }
  ]
}
```

TabularAudit uses .NET `CultureInfo` through `settings.culture`, so decimal and thousands separators — and date parsing — follow the selected culture. For example, `en-US` and .NET's `es-NI` commonly interpret `1,250.50` as one thousand two hundred fifty point fifty. Other cultures may use different separators.

---

## Output Example

**Console summary:**

```
TabularAudit Report
-------------------
File: customers.xlsx
Rules: customers-rules.json (schemaVersion 0.1)
Culture: es-NI
Rows analyzed: 1,250
Columns analyzed: 8

Result: FAILED

Findings:
  Errors:   12
  Warnings: 7
  Info:     0

Top issues:
  [ERROR]   (email-column)      Missing required column: Email
  [ERROR]   (customerid-unique) Duplicate CustomerId found: CUST-00045
  [WARNING] (email-format)      Invalid email format at row 28: john.doe@
  [ERROR]   (status-catalog)    Invalid Status at row 104: Suspended

Report generated: ./reports/customers-audit-report.json
Exit code: 1
```

**JSON report (schema):**

```json
{
  "tool": "TabularAudit", "version": "0.1.0", "schemaVersion": "0.1",
  "generatedAt": "2026-07-07T22:54:00-06:00",
  "input": {
    "file": "customers.xlsx", "rulesFile": "customers-rules.json",
    "dataset": "Customers", "culture": "es-NI", "redacted": false
  },
  "summary": {
    "result": "FAILED", "exitCode": 1,
    "rowsAnalyzed": 1250, "columnsAnalyzed": 8,
    "findings": { "error": 12, "warning": 7, "info": 0, "total": 19 }
  },
  "findings": [
    { "id": "email-column", "severity": "error", "ruleId": "required_column",
      "column": "Email", "row": null, "value": null,
      "message": "Missing required column: Email" },
    { "id": "customerid-unique", "severity": "error", "ruleId": "unique",
      "column": "CustomerId", "row": 45, "value": "CUST-00045",
      "message": "Duplicate CustomerId found: CUST-00045" }
  ]
}
```

With `--redact-values`, sensitive `value` fields are replaced by `***REDACTED***`.

---

## Exit Codes

TabularAudit uses conventional exit codes so it slots directly into CI/CD pipelines:

| Code | Meaning                                                                          |
| ---- | -------------------------------------------------------------------------------- |
| `0`  | Validation ran and found **no data errors** (`PASSED`)                           |
| `1`  | Validation ran and found **data errors** (`FAILED`)                              |
| `2`  | **Technical/execution error** (missing file/sheet, password-protected, invalid rules, unsupported format) |

By default, `error`-severity findings produce exit code `1`; `warning`s do **not** cause failure. Customizing the threshold via `--fail-on` is planned for Phase 3.

---

## Architecture

TabularAudit follows a layered / Clean Architecture with dependencies pointing toward the domain. The CLI acts as the **composition root**: it contains no business logic — it only registers implementations and executes the use case.

```
                       TabularAudit.Domain
                              |
                              | (depends on)
                     TabularAudit.Application
                        |                  |
                        | (depends on)     | (depends on)
             TabularAudit.Cli     TabularAudit.Infrastructure
            (composition root)   (implements the abstractions)
```

- **Domain** depends on nothing.
- **Application** depends on Domain and defines the abstractions (`IFileReader`, `IRuleLoader`, `IReportWriter`, `IRuleEngine`).
- **Infrastructure** depends on Application and Domain to implement those abstractions.
- **Cli** depends on Application and Infrastructure to compose and run:

```csharp
services.AddApplication();     // use cases + abstractions
services.AddInfrastructure();  // implementations: CSV, Excel, JSON, FileSystem
```

Each rule implements `IValidationRule` and is registered via Strategy + Factory: adding a rule means creating the class, registering it by its `ruleId`, and adding tests — without touching the core or the CLI.

---

## Roadmap

| Phase                       | Goal                                        | Key deliverables                                                                 |
| --------------------------- | ------------------------------------------- | -------------------------------------------------------------------------------- |
| **Phase 0 — Definition** ✅ | Idea → technical specification              | Brief · MVP scope · Architecture · JSON schema with settings · Backlog · README  |
| **Phase 1 — Functional MVP** ✅ | CLI validating CSV & Excel with basic rules | `validate` · CSV/Excel · rules + settings · exit codes · tests · samples · alpha/beta/1.0 |
| **Phase 2 — Publishable**   | Professional open-source repository         | README (EN+ES) · docs · examples · GitHub Actions · Release `v0.1.0` · CHANGELOG  |
| **Phase 3 — Enterprise value** | Useful in real scenarios                 | Templates (customers/sales/payments/credit/inventory) · MD/HTML reports · `--fail-on` |
| **Phase 4 — Evolution**     | Professional extensions                     | REST API · dashboard · NuGet · SQL/PostgreSQL · external catalogs · reconciliation · profiler |

**Internal MVP releases:** `v0.1.0-alpha` (CLI + CSV + minimal rules + console + exit codes) → `v0.1.0-beta` (Excel + JSON report + fuller rule catalog + settings) → `v0.1.0-rc` (hardening: CI, docs, release checklist) → **`v0.1.0` (this version — feature-complete, ready for tag)**.

---

## Project Status

**`v0.1.0` — Phase 1 (Functional MVP): feature-complete and hardened, ready for tag.** CSV and Excel `.xlsx` are validated end-to-end with the full v0.1 rule catalog (`required_column`, `required`, `email`, `allowed_values`, `unique`, `unique_combination`, `date`, `min`/`max`, `min_length`/`max_length`, `regex`, `number`, `integer`, `decimal`, `boolean`). Build and the three test suites (unit, integration, golden) run on every push/PR via GitHub Actions. See [docs/release-notes/v0.1.0.md](docs/release-notes/v0.1.0.md) for the full release notes and [docs/release-checklist.md](docs/release-checklist.md) for the remaining pre-tag steps. **No git tag or release exists yet** — creating one is a maintainer decision.

The Phase 0 definition below remains the approved baseline that this implementation was built against:

| Element                     | Status    |
| --------------------------- | --------- |
| Product Vision              | Approved  |
| Problem Statement           | Approved  |
| MVP Scope                   | Approved  |
| Non-Goals                   | Approved  |
| Functional Requirements     | Approved  |
| Non-Functional Requirements | Approved  |
| CLI Contract                | Approved  |
| Rules Schema                | Approved  |
| Report Schema               | Approved  |
| Architecture                | Approved  |
| Testing Strategy            | Approved  |
| Roadmap                     | Approved  |
| Open Source Checklist       | Approved  |

The frozen **Product & Technical Specification v0.1** is the normative baseline for all implementation, prompts, and technical decisions going forward.

**Non-goals for v0.1:** web UI / dashboard, REST API, published NuGet package, direct database connections, external-catalog validation, automatic data correction, additional formats (`.xls`, JSON, Parquet, TSV), YAML rules, and HTML/Markdown reports (these arrive in later phases).

---

## Contributing

Contributions are welcome. Please read [`CONTRIBUTING.md`](CONTRIBUTING.md) and our [`CODE_OF_CONDUCT.md`](CODE_OF_CONDUCT.md).

- **Issues & PRs:** use the provided templates.
- **Quality gates:** `dotnet build` + `dotnet test` (unit / integration / golden) run on every push and pull request via GitHub Actions.
- **Rules:** add a rule by implementing `IValidationRule`, registering it by `ruleId`, and adding golden tests.

---

## License

Distributed under the **MIT License**. See [`LICENSE`](LICENSE) for details.

---

<sub>Built with C# and .NET 10 LTS · Data quality validation for CSV and Excel · Made for teams that import data into systems that matter.</sub>
