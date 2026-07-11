# Performance — methodology and current status

## Goal

The frozen spec (§8, Non-Functional Requirements) sets two different bars:

- **CSV** must stream: target of ~100k rows "in seconds". `CsvFileReader` reads row-by-row via
  CsvHelper and never materializes the file.
- **Excel `.xlsx`** must be read "efficiently, avoiding unnecessary loads", but the MVP **may set
  reasonable size limits**, and the ~100k-row target for Excel is explicitly something to
  **validate against representative samples before committing to it** — it is not a promise.

That validation has **not** been performed yet. Until it is, TabularAudit makes no performance
claim for large Excel files.

## Known limitation: ClosedXML memory model

`ExcelFileReader` uses ClosedXML, which loads the entire workbook into memory; the reader then
materializes all rows before validation starts. This is a deliberate trade-off (typed cells,
cached formula values, no Office dependency) permitted by the spec's Excel caveat. Expect memory
usage proportional to workbook size — roughly an order of magnitude above the raw file size for
dense sheets. Very large workbooks (hundreds of thousands of rows, many columns) may be slow or
memory-hungry; CSV is the recommended format at that scale.

Deliberately **not** in CI: a 100k-row generation+validation test would add minutes and
gigabyte-level memory pressure to every pipeline run for a number that only needs to be measured
when the reader implementation changes.

## Manual benchmark methodology

1. **Generate a representative workbook** (only when benchmarking; do not commit it). Create a
   temporary console project and generate with ClosedXML — same library the reader uses:

   ```csharp
   using ClosedXML.Excel;
   using var wb = new XLWorkbook();
   var ws = wb.AddWorksheet("Data");
   ws.Cell(1, 1).Value = "CustomerId"; ws.Cell(1, 2).Value = "Email";
   ws.Cell(1, 3).Value = "Status";     ws.Cell(1, 4).Value = "CreatedAt";
   for (var i = 2; i <= 100_001; i++)
   {
       ws.Cell(i, 1).Value = $"CUST-{i:D6}";
       ws.Cell(i, 2).Value = $"user{i}@example.com";
       ws.Cell(i, 3).Value = i % 97 == 0 ? "Suspended" : "Active"; // sprinkle findings
       ws.Cell(i, 4).Value = new DateTime(2026, 1, 1).AddDays(i % 365);
   }
   wb.SaveAs("bench-100k.xlsx");
   ```

2. **Run the validation and measure** wall time and peak memory:

   ```bash
   dotnet build --configuration Release
   # Linux/macOS:
   /usr/bin/time -v dotnet run --project src/TabularAudit.Cli --configuration Release --no-build -- \
       validate bench-100k.xlsx --rules samples/customers-rules.json --output ./out/bench-report.json
   # Windows (PowerShell): use Measure-Command for wall time and Get-Process peak working set,
   # or a profiler (dotnet-counters / PerfView) for memory.
   ```

3. **Repeat for CSV** with an equivalent 100k-row `.csv` to confirm the streaming path stays
   within "seconds", per the spec's CSV requirement.

## Criteria

| Scenario | Target | Source |
| --- | --- | --- |
| CSV, 100k rows | Completes in seconds; flat memory profile (streaming) | Spec §8, committed |
| Excel, 100k rows | Measure first; acceptable = completes without exhausting typical workstation memory (< a few GB peak) and in tens of seconds | Spec §8, **to be validated, not promised** |

If the Excel measurement is unacceptable for real-world files, the follow-up options are a
streaming OpenXML reader (SAX-style via `OpenXmlReader`) or a documented row-count guard — both
post-MVP decisions.

## Recording results

When a benchmark is run, record machine specs, file shape (rows × columns, types), wall time, and
peak memory in this file under a dated "Results" section, so the numbers stay attached to the
methodology that produced them.
