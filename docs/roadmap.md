# Roadmap

| Phase | Goal | Key deliverables |
| --- | --- | --- |
| **Phase 0 — Definition** ✅ | Idea → technical specification | Brief · MVP scope · Architecture · JSON schema with settings · Backlog · README |
| **Phase 1 — Functional MVP** | CLI validating CSV & Excel with basic rules | `validate` · CSV/Excel · rules + settings · exit codes · tests · samples · alpha/beta/1.0 |
| **Phase 2 — Publishable** | Professional open-source repository | README (EN+ES) · docs · examples · GitHub Actions · Release `v0.1.0` · CHANGELOG |
| **Phase 3 — Enterprise value** | Useful in real scenarios | Templates (customers/sales/payments/credit/inventory) · MD/HTML reports · `--fail-on` |
| **Phase 4 — Evolution** | Professional extensions | REST API · dashboard · NuGet · SQL/PostgreSQL · external catalogs · reconciliation · profiler |

**Internal MVP releases:** `v0.1.0-alpha` ✅ **code complete** (CLI + CSV + minimal rules + console + exit codes) → `v0.1.0-beta` ✅ **code complete** (Excel + JSON report + fuller rule catalog + settings) → `v0.1.0-rc` ✅ **hardening complete** (CI, docs, release checklist, dependency cleanup) → `v0.1.0` ✅ **feature-complete, ready for tag** — see [release-notes/v0.1.0.md](release-notes/v0.1.0.md). No git tag has been created yet — tagging is a release decision; see [release-checklist.md](release-checklist.md).

## Phase 1 backlog

| ID | Story | Priority | Status | ID | Story | Priority | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| TA-001 | Base solution | High | ✅ Done | TA-016 | Detect duplicates | High | ✅ Done |
| TA-002 | Layered structure | High | ✅ Done | TA-017 | Console summary | High | ✅ Done |
| TA-003 | `validate` command | High | ✅ Done | TA-018 | JSON report | High | ✅ Done |
| TA-004 | Validate arguments | High | ✅ Done | TA-019 | Classify by severity | High | ✅ Done |
| TA-005 | Command help | Medium | ✅ Done | TA-020 | Exit codes 0/1/2 | High | ✅ Done |
| TA-006 | Read CSV (streaming) | High | ✅ Done | TA-021 | `settings` block (culture/CSV/empty values) | High | ✅ Done |
| TA-007 | Read Excel `.xlsx` | High | ✅ Done (beta) | TA-022 | `--redact-values` | Medium | ✅ Done |
| TA-008 | Normalize headers | High | ✅ Done | TA-023 | Unit tests | High | ✅ Done |
| TA-009 | Missing file/sheet/password | High | ✅ Done | TA-024 | Golden file tests | High | ✅ Done |
| TA-010 | Unsupported formats | Medium | ✅ Done | TA-025 | README (EN + ES) | High | ✅ Done |
| TA-011 | Load JSON rules + `schemaVersion` | High | ✅ Done | TA-026 | Examples in `/samples` | High | ✅ Done |
| TA-012 | `required_column` (unified) | High | ✅ Done | TA-027 | GitHub Actions | Medium | ✅ Done (rc) |
| TA-013 | Required fields | High | ✅ Done | TA-028 | Release `v0.1.0-alpha` | Medium | ✅ Code complete (untagged) |
| TA-014 | Basic types (culture-aware) | High | ✅ Done | TA-029 | Release `v0.1.0-beta` | Medium | ✅ Code complete (untagged) |
| TA-015 | Allowed values | High | ✅ Done | TA-030 | Release `v0.1.0` | Medium | 🚧 Ready for tag (human decision pending) |

See the full [Product & Technical Specification v0.1](../TabularAudit-Spec-v0.1.md) for detailed functional and non-functional requirements behind each item.
