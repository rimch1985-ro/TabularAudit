# Rules Schema

## Design principle: everything is a rule

To keep the engine uniform and extensible, there is no separate `requiredColumns` block. A column's mandatory presence is expressed as a `required_column` rule inside `rules`, like any other. This removes duplicated responsibilities and keeps adding/removing validations a single, consistent operation.

Each rule carries a stable `id` (for traceability in the report) and a `severity`.

## Structure (MVP, JSON) with `schemaVersion` and `settings`

```json
{
  "schemaVersion": "0.1",
  "dataset": "Customers",
  "settings": {
    "culture": "es-NI",
    "headers": { "trim": true, "caseSensitive": false },
    "values": { "trim": true, "emptyValues": ["", "NULL", "N/A", "-"] },
    "csv": { "delimiter": ",", "encoding": "utf-8" }
  },
  "rules": [
    { "id": "customerid-column", "rule": "required_column", "column": "CustomerId", "severity": "error" },
    { "id": "email-column", "rule": "required_column", "column": "Email", "severity": "error" },
    { "id": "customerid-required", "rule": "required", "column": "CustomerId", "severity": "error" },
    { "id": "customerid-unique", "rule": "unique", "column": "CustomerId", "severity": "error" },
    { "id": "email-format", "rule": "email", "column": "Email", "severity": "warning" },
    { "id": "status-catalog", "rule": "allowed_values", "column": "Status",
      "values": ["Active", "Inactive", "Blocked"], "severity": "error" },
    { "id": "createdat-date", "rule": "date", "column": "CreatedAt",
      "format": "yyyy-MM-dd", "severity": "error" }
  ]
}
```

## Schema fields

| Field | Level | Type | Description |
| --- | --- | --- | --- |
| `schemaVersion` | Root | string | Rules format version (required since v0.1) |
| `dataset` | Root | string | Logical dataset name (informative) |
| `settings` | Root | object | Culture and format/reading options (see below) |
| `rules` | Root | object[] | List of rules to apply |
| `id` | Rule | string | Stable rule identifier (appears in the report) |
| `rule` | Rule | string | Rule type identifier (see catalog) |
| `column` | Rule | string | Target column (cell/column rules) |
| `columns` | Rule | string[] | Target columns (for `unique_combination`) |
| `severity` | Rule | enum | `error` \| `warning` \| `info` (default `error`) |
| `values` | Rule | any[] | Allowed catalog (for `allowed_values`) |
| `format` | Rule | string | Date format (for `date`) |
| `min` / `max` | Rule | number | Numeric bounds |
| `minLength` / `maxLength` | Rule | number | Length bounds (parameters used by the `min_length` / `max_length` rules — see note below) |
| `pattern` | Rule | string | Regular expression (for `regex`) |

> **Naming note:** `min_length` and `max_length` (snake_case) are **rule type identifiers** — the value of the `rule` field, e.g. `"rule": "min_length"`. `minLength` and `maxLength` (camelCase) are **parameter/property names** carried by a rule object (here, and in any implementation DTO) that hold the numeric bound for that rule. They are not interchangeable and neither is a `ruleId`: a rule's `id` is its own stable identifier (e.g. `"id": "name-min-length"`), independent of both.

## `settings` block (culture and data format)

| Field | Description | Example |
| --- | --- | --- |
| `culture` | Regional culture for interpreting numbers and dates | `es-NI`, `es-GT`, `en-US` |
| `headers.trim` | Trim whitespace in headers | `true` |
| `headers.caseSensitive` | Case-sensitive header comparison | `false` |
| `values.trim` | Trim whitespace in cell values | `true` |
| `values.emptyValues` | Strings treated as "empty" (matched case-insensitively: `"NULL"`, `"null"`, and `"Null"` are all the same marker) | `["", "NULL", "N/A", "-"]` |
| `csv.delimiter` | CSV field delimiter | `,` or `;` |
| `csv.encoding` | CSV file encoding | `utf-8`, `latin1` |

TabularAudit uses .NET `CultureInfo` through `settings.culture`, so decimal/thousands separators and date parsing follow the selected culture. For example, `en-US` and .NET's `es-NI` commonly interpret `1,250.50` as one thousand two hundred fifty point fifty. **The exact separators for a given culture name come from .NET's own `CultureInfo` data, not from an assumption about what that culture "should" use** — see the `min`/`max`/`date` notes below.

## Rule catalog

**Structural rules**

| Rule | Description |
| --- | --- |
| `required_column` | The column must exist |
| `forbidden_column` | The column should not be present |
| `min_columns` | Minimum expected number of columns |
| `max_columns` | Maximum allowed number of columns |

**Cell rules**

| Rule | Description | Rule | Description |
| --- | --- | --- | --- |
| `required` | Cannot be empty | `regex` | Matches a regular expression |
| `string` | Must be text | `allowed_values` | Within an allowed catalog |
| `number` | Must be numeric | `min` | Minimum value |
| `integer` | Must be an integer | `max` | Maximum value |
| `decimal` | Must be a decimal | `min_length` | Minimum length |
| `date` | Valid date (supports `format`) | `max_length` | Maximum length |
| `boolean` | Must be a boolean | `email` | Valid email format |

**Set rules**

| Rule | Description |
| --- | --- |
| `unique` | A column's values must not repeat |
| `unique_combination` | A combination of columns must not repeat |
| `row_count_min` | Minimum expected row count (post-MVP) |
| `row_count_max` | Maximum allowed row count (post-MVP) |

See the [Report Schema](../TabularAudit-Spec-v0.1.md#11-report-schema) for how findings produced by these rules are reported.

## Implementation status (v0.1.0-alpha.4)

Implemented: `required_column`, `required`, `email`, `allowed_values`, `unique`, `unique_combination`, `date`, `min`, `max`, `min_length`, `max_length`, `regex`, `number`, `integer`, `decimal`, `boolean`.
Not implemented yet (silently skipped — see below): `forbidden_column`, `min_columns`, `max_columns`, `string`, `row_count_min`, `row_count_max`.

A rule of an unimplemented type never breaks the run: the engine simply does not evaluate it, so a rules file that already declares e.g. `string` for a future increment keeps working today without producing findings for that rule.

## Behavior decisions

These are implementation decisions for rules that the schema itself leaves open. They may be revisited in later increments; until then, this is the documented, tested behavior. In every rule below, "empty" means empty per `values.emptyValues`/`values.trim` (see the `emptyValues` note further down) — pair a rule with a `required` rule on the same column if that column must also be mandatory, so a single missing value doesn't produce two findings (one from `required`, one from the other rule).

**`email`**
- Practical email format check, not full RFC 5322 validation: exactly one `@`, non-empty local and domain parts, the domain contains a dot, and the value has no whitespace.
- Deliberately plain string comparison, not a regex, to rule out catastrophic-backtracking (ReDoS) risk entirely.
- Empty values are ignored (no finding); use a `required` rule on the same column to make it mandatory.

**`allowed_values`**
- The value must belong to the rule's `values` catalog.
- Comparison is ordinal / case-sensitive (`"active"` does **not** match `"Active"`). No culture-aware or case-insensitive matching yet, and no setting currently exists to change this.
- Empty values are ignored (no finding); use a `required` rule on the same column if needed.
- A rule with an absent or empty `values` catalog is a **rules configuration error** — a technical/execution error (exit code 2), not a data finding — checked eagerly, before any row is read.

**`unique`**
- The first occurrence of a value is always valid.
- Every later repeated **non-empty** value generates one finding.
- Empty values are ignored (no finding); use a `required` rule on the same column if needed.
- Comparison is ordinal / case-sensitive; respects `values.trim`.

**`unique_combination`**
- Uses `rule.columns` (not `column`) to build a composite key from multiple columns.
- The first occurrence of a combination is always valid.
- Every later repeated **non-empty** combination generates one finding. A combination is "empty" (ignored) only when *every* one of its columns is empty for that row — a combination with some but not all columns empty is still checked for duplicates.
- If `unique_combination` references a column that does not exist in the dataset, that is reported once as a **structural finding** (the same treatment `required_column` gives a missing column) — not a thrown exception, since it's a data/rules-authoring problem, not a failure of the tool itself.

**`date`**
- An explicit `format` always wins, parsed with .NET's exact-format parsing (`yyyy-MM-dd`, etc.) against the invariant culture — a format string is unambiguous regardless of locale.
- Without a `format`, the value is parsed against `settings.culture` (so `07/05/2026` means a different date under `en-US` than under `es-NI`).
- Empty values are ignored (no finding); use a `required` rule on the same column if needed.
- An invalid `settings.culture` is a **technical/execution error** (exit code 2) — but only checked when the rule actually needs it, i.e. when no `format` is given.

**`min` / `max`**
- Numeric comparison against `rule.min` / `rule.max` (inclusive: `min` accepts values equal to it, `max` too). Decimals are supported.
- Numbers are parsed using `settings.culture` via `CulturalParsing`, following .NET's real `CultureInfo` separators for that culture name (do not assume a culture's separators from its name — verify with .NET if unsure).
- A value that isn't a valid number for that culture produces a **data finding** ("not a valid number"), not a technical error — the file is malformed, not the rule.
- Empty values are ignored (no finding); use a `required` rule on the same column if needed.
- A rule with no configured `min` (or `max`), or an invalid `settings.culture`, is a **technical/execution error** (exit code 2), checked before any row is read.

**`number` / `decimal`**
- Same numeric parsing as `min`/`max` (via `CulturalParsing`, `settings.culture`-aware). `number` and `decimal` accept the same values — integers and decimals alike (`"10"` is a valid `decimal`, since every whole number is a valid decimal in numeric-type terms) — and exist as separate rule ids only because the schema declares them separately.
- The report always carries the original, unmodified cell value; neither rule rewrites or normalizes it.
- Empty values are ignored (no finding); use a `required` rule on the same column if needed.
- An invalid `settings.culture` is a **technical/execution error** (exit code 2), checked before any row is read.

**`integer`**
- Parses as a whole number under `settings.culture`; thousands separators are accepted, but the culture's **decimal separator is never accepted, at all** — including a trailing `.0`. `"10.0"` is rejected as not-an-integer even though it is mathematically whole; use `decimal` or `number` if a fractional representation of a whole number should be accepted. This keeps the rule simple and predictable instead of trying to detect "zero fractional part".
- Empty values are ignored (no finding); use a `required` rule on the same column if needed.
- An invalid `settings.culture` is a **technical/execution error** (exit code 2), checked before any row is read.

**`boolean`**
- **Not** culture-aware — the accepted value set is fixed, not driven by `settings.culture`, to keep behavior simple and predictable. Matching is case-insensitive.
- Accepted as true: `true`, `1`, `yes`, `y`, `si`, `sí`.
- Accepted as false: `false`, `0`, `no`, `n`.
- Anything else produces a finding.
- Empty values are ignored (no finding); use a `required` rule on the same column if needed.

**`min_length` / `max_length`**
- Text length checks against `rule.minLength` / `rule.maxLength`, measured after `values.trim` (same normalization as everywhere else).
- Empty values are ignored (no finding); use a `required` rule on the same column if needed.
- A rule with no configured `minLength` (or `maxLength`) is a **technical/execution error** (exit code 2), checked before any row is read.

**`regex`**
- Matches the value against `rule.pattern`.
- Every match runs under a bounded timeout (250ms) to guard against catastrophic backtracking (ReDoS) from an author-supplied pattern.
- Empty values are ignored (no finding); use a `required` rule on the same column if needed.
- An absent/empty `pattern`, an invalid pattern, **or a match timeout** are all **technical/execution errors** (exit code 2) — a misbehaving pattern is a rules-authoring problem, risky enough that downgrading it to a data finding would hide the real issue. The pattern is compiled and validated before any row is read.
- `email` remains deliberately regex-free (see above); `regex` is for everything else that needs pattern matching.

**`emptyValues`**
- `values.emptyValues` is matched **case-insensitively**: `"NULL"`, `"null"`, and `"Null"` are all treated as the same empty marker, because enterprise CSV/Excel exports mix casing for the same intended meaning. This applies everywhere emptiness is checked — `required`, and the "ignore empty" behavior of every other cell rule above.

**Rule configuration is validated before the input file is opened**
- A misconfigured rule (missing `min`/`max`/`minLength`/`maxLength`/`pattern`/`values`, an invalid `regex` pattern, or an invalid `settings.culture` needed by `date`/`min`/`max`/`number`/`integer`/`decimal`) is caught during rules-file validation, *before* TabularAudit opens the CSV — so a bad rules file never leaves an input file handle open across a technical-error exit.

**Redaction (`--redact-values`)**
- Masks `finding.value` to `"***REDACTED***"` (only when it isn't already `null`).
- Also prevents the original cell value from being included in `finding.message` — every rule builds a **neutral** message when redaction is on, and its normal detailed message otherwise:

  | Rule | Neutral message |
  | --- | --- |
  | `required` | "Required value is missing." |
  | `email` | "Invalid email format." |
  | `allowed_values` | "Value is not in the allowed catalog." |
  | `unique` | "Duplicate value found." |
  | `unique_combination` (duplicate) | "Duplicate combination found." |
  | `date` | "Invalid date value." |
  | `min` | "Value is below the minimum allowed." |
  | `max` | "Value is above the maximum allowed." |
  | `min_length` | "Value is shorter than the minimum length." |
  | `max_length` | "Value is longer than the maximum length." |
  | `regex` | "Value does not match the required pattern." |
  | `number` | "Invalid number value." |
  | `integer` | "Invalid integer value." |
  | `decimal` | "Invalid decimal value." |
  | `boolean` | "Invalid boolean value." |

- `required_column`'s message, and `unique_combination`'s structural "missing column(s)" message, are unaffected by redaction — they only ever name a *column*, never a cell value.
- `id`, `ruleId`, `severity`, `column`, and `row` are always reported in full, redacted or not — only the cell value itself is masked.
