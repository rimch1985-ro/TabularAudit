# Architecture

TabularAudit follows a layered / Clean Architecture with dependencies pointing toward the domain. The CLI is the **composition root**: it contains no business logic — it only registers implementations and executes the use case.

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

## Dependency rule

- **Domain** depends on nothing.
- **Application** depends on Domain and defines the abstractions (`IFileReader`, `IRuleLoader`, `IReportWriter`, `IRuleEngine`).
- **Infrastructure** depends on Application and Domain to implement those abstractions.
- **Cli** depends on Application and Infrastructure to compose and run:

```csharp
services.AddApplication();     // use cases + abstractions
services.AddInfrastructure();  // implementations: CSV, Excel, JSON, FileSystem
```

## Conceptual modules

- **CLI Layer** — parses `tabular-audit validate <file> --rules <rules-file>`, registers dependencies (composition root), invokes the use case, and presents the result. No business logic.
- **Application Layer** — `ValidateTabularFileUseCase` coordinates: read file, load rules, run validations, generate report, return result. Defines the abstractions the infrastructure implements.
- **Domain Layer** — concepts: `AuditRule`, `AuditFinding`, `AuditReport`, `Severity`, `ColumnDefinition`, `TabularRow`, `ValidationResult`, `AuditSettings`. No external dependencies.
- **Infrastructure Layer** — technical details: reading CSV/Excel, loading JSON rules, writing reports, file system access.

## Rule engine extensibility

Each rule implements `IValidationRule` and is registered via **Strategy + Factory**. Adding a rule means: (1) create the class, (2) register it by its `ruleId`, (3) add its tests — without touching the engine core or the CLI.

## Technical dependencies (as implemented)

| Need | Chosen | License | Notes |
| --- | --- | --- | --- |
| CLI argument parsing | Minimal hand-rolled parser (`ValidateCommandParser`) | — | The `validate` contract is small enough that a dependency wasn't warranted; revisit (e.g. `System.CommandLine`) if the CLI surface grows. |
| CSV reading | `CsvHelper` | MIT | Streaming, quote-aware; reads row-by-row without materializing the file. |
| Excel `.xlsx` reading | `ClosedXML` | MIT | No Office/native dependency; typed cells; cached formula values read without evaluation. Loads the workbook into memory — see [performance.md](performance.md). |
| JSON serialization | `System.Text.Json` | (BCL) | Rules loading and report writing. |
| Dependency injection | `Microsoft.Extensions.DependencyInjection` | MIT | Composition root in the CLI; `Abstractions` in Application/Infrastructure. |
| Testing | `xUnit` + `FluentAssertions` 6.x | Apache-2.0 / Apache-2.0 | FluentAssertions pinned to 6.12.x for its permissive license (7+ changed licensing). |

See the full [Product & Technical Specification v0.1](../TabularAudit-Spec-v0.1.md) for the normative baseline.
