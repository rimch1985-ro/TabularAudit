# Samples

Runnable examples used to exercise TabularAudit end-to-end and as fixtures for integration and golden file tests.

| File | Description |
| --- | --- |
| `customers.csv` | Sample customer file with intentional issues: a missing `Email`, a duplicate `CustomerId`, a malformed email, an out-of-catalog `Status`, and an invalid `CreatedAt` date. |
| `customers.xlsx` | Same dataset as `customers.csv`, in Excel format (single sheet, `Customers`). |
| `customers-rules.json` | Rules file (`schemaVersion 0.1`) validating the fields above, matching the example in the root [README.md](../README.md#rules-example). |

Once the `validate` command is implemented (Phase 1), run:

```bash
dotnet run --project src/TabularAudit.Cli -- validate samples/customers.csv --rules samples/customers-rules.json
dotnet run --project src/TabularAudit.Cli -- validate samples/customers.xlsx --rules samples/customers-rules.json
```
