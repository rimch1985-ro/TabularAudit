# Errata — Product & Technical Specification v0.1 (frozen)

The [Product & Technical Specification v0.1](../../TabularAudit-Spec-v0.1.md) is **frozen** as the
normative baseline for Phase 1 implementation. By governance, the frozen document is never edited;
factual corrections discovered during implementation are recorded here instead. An erratum does
not change the functional contract — it corrects an incorrect *example* or statement in the spec's
prose.

## E-001 — `es-NI` number-format example is incorrect (a.k.a. finding N-03)

**Where in the spec:** §2 (Problem Statement), §10.4 (`settings` block note), and §14's
representative test case *"Número con cultura es-NI: `1.250,50` con `culture=es-NI` →
interpretado como 1250.50 (válido)"*.

**What the spec says:** it presents `1.250,50` (comma as decimal separator, period as thousands
separator) as the format that `culture: "es-NI"` interprets as one thousand two hundred fifty
point fifty.

**What is actually true:** TabularAudit parses numbers and dates through .NET's
`CultureInfo.GetCultureInfo(settings.culture)`. .NET's real culture data for `es-NI` uses `.` as
the **decimal** separator and `,` as the **group** separator — the same convention as `en-US`.
Verified empirically during v0.1.0-alpha.3:

```
CultureInfo.GetCultureInfo("es-NI").NumberFormat.NumberDecimalSeparator  == "."
CultureInfo.GetCultureInfo("es-NI").NumberFormat.NumberGroupSeparator   == ","
decimal.TryParse("1.250,50", NumberStyles.Number, esNI, out _)          == false
decimal.TryParse("1,250.50", NumberStyles.Number, esNI, out _)          == true   (1250.50)
```

So under `culture: "es-NI"`, the spec's §14 test case as written would **fail**, not pass:
`1.250,50` is not a valid es-NI number in .NET.

**What was corrected (v0.1.0-alpha.4, finding N-01):** `README.md`, `README.es.md`, the XML doc
comment in `MinRule.cs`, `docs/rules-schema.md`, and `docs/es/rules-schema.md` now state that
separators follow .NET's actual `CultureInfo` data for the declared culture, and use `1,250.50`
as the es-NI/en-US example. The frozen spec itself remains untouched.

**Contract impact:** none. `settings.culture` remains the single source of regional culture for
number and date interpretation, exactly as the spec defines. The only correction is *which
concrete separator convention* .NET associates with the `es-NI` culture name. Rules authors who
need comma-decimal parsing should declare a culture whose .NET data uses that convention (e.g.
`es-ES`, `de-DE`) rather than assuming it from a culture name.

**Recommendation for a future spec revision:** replace the `1.250,50`/`es-NI` example with either
`1,250.50`/`es-NI` (matching .NET) or `1.250,50`/`es-ES` (matching the intended comma-decimal
illustration), and note that separator conventions come from .NET `CultureInfo` data.
