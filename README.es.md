# TabularAudit

> **Valida tus datos tabulares antes de que rompan tu proceso de negocio.**
> *(“Validate your tabular data before it breaks your business process.”)*

**TabularAudit** es una herramienta de línea de comandos (CLI) open source que valida archivos tabulares — **CSV y Excel (`.xlsx`)** — *antes* de que sean importados a sistemas empresariales, bases de datos o procesos financieros. La validación se define mediante reglas externas y configurables (**JSON** en el MVP), no mediante código embebido.

Construida con **C# y .NET 10 LTS** (`net10.0`).

> 🌐 **Idioma:** Esta es la traducción al español. La versión principal del proyecto está en inglés: **[README.md](README.md)**. Ante cualquier diferencia, prevalece la versión en inglés.

> ⚠️ **Estado del proyecto:** `v0.1.0` — **completo a nivel de funcionalidad y listo para tag**: validación de CSV y Excel `.xlsx`, el catálogo completo de reglas v0.1, `--sheet`, `--redact-values` (enmascara tanto `value` como `message`), exit codes `0/1/2`, y CI mediante GitHub Actions. Todas las validaciones de build/test/smoke pasan; ver [docs/release-notes/v0.1.0.md](docs/release-notes/v0.1.0.md). **Aún no se ha publicado ningún tag ni GitHub Release** (NuGet y GitHub Releases pendientes — ver [docs/release-checklist.md](docs/release-checklist.md)). La [Especificación de Producto y Técnica v0.1](TabularAudit-Spec-v0.1.md) sigue siendo la baseline normativa congelada (ver [docs/errata](docs/errata/spec-v0.1-errata.md) para una errata documentada).

---

## Tabla de contenidos

- [Por qué TabularAudit](#por-qué-tabularaudit)
- [El problema](#el-problema)
- [Funcionalidades](#funcionalidades)
- [Instalación](#instalación)
- [Uso](#uso)
- [Ejemplo de reglas](#ejemplo-de-reglas)
- [Ejemplo de salida](#ejemplo-de-salida)
- [Códigos de salida](#códigos-de-salida)
- [Arquitectura](#arquitectura)
- [Roadmap](#roadmap)
- [Estado del proyecto](#estado-del-proyecto)
- [Contribución](#contribución)
- [Licencia](#licencia)

---

## Por qué TabularAudit

En la práctica empresarial, los datos rara vez llegan limpios. Antes de que un archivo entre a un sistema, suele pasar por manos humanas o por integraciones frágiles entre sistemas heterogéneos. El resultado: importaciones que fallan a la mitad, datos corruptos que contaminan silenciosamente reportes y conciliaciones, retrabajo manual y riesgo financiero/regulatorio cuando los datos afectan créditos, pagos, inventario o contabilidad.

TabularAudit es un punto de control confiable, auditable y automatizable que se ejecuta **antes** de cargar datos a un ERP, un CRM, un data warehouse o una base de datos transaccional.

**Principios de diseño:**

- **Separación de responsabilidades** — arquitectura por capas / Clean Architecture, con las dependencias apuntando hacia el dominio.
- **Motor de reglas extensible** — agregar una regla no requiere reescribir el núcleo.
- **Salida legible por humanos y por máquinas** — resumen en consola + reporte JSON para pipelines de CI/CD.
- **Procesamiento 100% local** — tus datos nunca se envían a servicios externos.
- **Comprensible en menos de dos minutos.**

---

## El problema

Los archivos que se van a importar contienen, de forma rutinaria, errores que solo se descubren cuando ya es tarde:

- Columnas faltantes, renombradas o en orden inesperado.
- Campos obligatorios vacíos (por ejemplo, un `CustomerId` sin valor).
- Tipos incorrectos: fechas en formatos mixtos, números con separadores locales, texto donde se espera un número.
- Valores fuera de catálogo (`Status = Suspended` cuando solo se aceptan `Active`, `Inactive`, `Blocked`).
- Duplicados en claves que deberían ser únicas.
- Rangos violados (montos negativos, fechas futuras imposibles, cantidades fuera de límite).

Un agravante regional (Nicaragua, Guatemala, Latinoamérica) es la **heterogeneidad cultural de los datos**: un mismo monto puede llegar como `1,250.50`, `1.250,50` o `Q1,250.50`, y una fecha como `07/05/2026` o `2026-05-07`. Un validador serio debe entender esa cultura regional en lugar de asumir un único formato — TabularAudit lo hace a través de su bloque `settings`.

Hoy esto se resuelve con scripts ad-hoc, macros frágiles o revisiones manuales. No hay suficiente tooling ligero, portable y configurable orientado a validar *antes* de importar. TabularAudit resuelve exactamente ese hueco.

---

## Funcionalidades

| Área          | Funcionalidad (MVP)                                                  |
| ------------- | -------------------------------------------------------------------- |
| Entrada       | Leer CSV (delimitador / encoding configurables)                     |
| Entrada       | Leer Excel `.xlsx` (hoja seleccionable)                             |
| Reglas        | Cargar reglas desde JSON con `schemaVersion`                        |
| Settings      | Cultura, encabezados, valores vacíos y opciones CSV                 |
| Estructura    | Validar columnas requeridas (`required_column`)                     |
| Datos         | Validar campos obligatorios (`required`)                            |
| Tipos         | texto, número, entero, decimal, fecha, booleano                     |
| Valores       | Validar valores permitidos (`allowed_values`)                       |
| Números       | Validar mínimos y máximos (`min` / `max`)                           |
| Duplicados    | Detectar duplicados por columna o combinación                       |
| Severidad     | Clasificar hallazgos: `error`, `warning`, `info`                    |
| Salida        | Resumen en consola + reporte JSON                                   |
| Códigos       | Exit codes `0` / `1` / `2`                                          |
| Privacidad    | `--redact-values` oculta valores sensibles como `***REDACTED***`    |
| QA            | Unit tests + golden file tests + samples ejecutables                |

Los datos **nunca** se modifican — TabularAudit detecta y reporta, no transforma el origen.

---

## Instalación

> Estas instrucciones aplican a `v0.1.0`. Hasta que se publique el primer release taggeado, la herramienta se compila desde el código fuente (abajo) — los samples de este README funcionan hoy.

**Requisitos:** [.NET 10 SDK](https://dotnet.microsoft.com/) (LTS).

**Compilar desde el código fuente:**

```bash
git clone https://github.com/rimch1985-ro/TabularAudit.git
cd TabularAudit
dotnet build
dotnet run --project src/TabularAudit.Cli -- validate customers.csv --rules customers-rules.json
```

Los **binarios self-contained** para Windows, Linux y macOS se publicarán en GitHub Releases a partir de `v0.1.0`.

---

## Uso

```bash
tabular-audit validate <archivo> --rules <archivo-de-reglas> [opciones]
```

| Opción                    | Requerido | Descripción                                          |
| ------------------------- | --------- | ---------------------------------------------------- |
| `<archivo>`               | Sí        | Ruta del archivo a validar (`.csv` o `.xlsx`)        |
| `--rules <ruta>`          | Sí        | Ruta del archivo de reglas JSON                      |
| `--output <ruta>`         | No        | Ruta del reporte JSON (por defecto `./reports/…`)    |
| `--format <console\|json>`| No        | Formato de salida (por defecto: ambos)               |
| `--sheet <nombre>`        | No        | Nombre de la hoja de Excel (por defecto: la primera) |
| `--redact-values`         | No        | Oculta valores sensibles en el reporte               |
| `--help`                  | No        | Muestra la ayuda del comando                         |

**Ejemplos:**

```bash
tabular-audit validate customers.xlsx --rules customers-rules.json
tabular-audit validate customers.csv  --rules customers-rules.json --output ./out/report.json
tabular-audit validate payments.csv   --rules payments-rules.json --redact-values
tabular-audit validate --help
```

---

## Ejemplo de reglas

Todo es una regla. No existe un bloque `requiredColumns` separado — la obligatoriedad de una columna se expresa como una regla `required_column`. Cada regla lleva un `id` estable (para trazabilidad) y una `severity`. El bloque `settings` declara la cultura regional y el formato.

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

TabularAudit usa `CultureInfo` de .NET mediante `settings.culture`, por lo que los separadores decimales y de miles — y el análisis de fechas — siguen la cultura seleccionada. Por ejemplo, `en-US` y el `es-NI` definido por .NET suelen interpretar `1,250.50` como mil doscientos cincuenta con cincuenta. Otras culturas pueden usar separadores distintos.

---

## Ejemplo de salida

**Resumen en consola:**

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

**Reporte JSON (esquema):**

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

Con `--redact-values`, los campos `value` sensibles se reemplazan por `***REDACTED***`.

---

## Códigos de salida

TabularAudit usa códigos de salida convencionales para integrarse directamente en pipelines de CI/CD:

| Código | Significado                                                                     |
| ------ | ------------------------------------------------------------------------------- |
| `0`    | Validación ejecutada y **sin errores de datos** (`PASSED`)                      |
| `1`    | Validación ejecutada y **con errores de datos** (`FAILED`)                      |
| `2`    | **Error técnico o de ejecución** (archivo/hoja faltante, protegido con contraseña, reglas inválidas, formato no soportado) |

Por defecto, los hallazgos con severidad `error` producen exit code `1`; los `warning` **no** provocan fallo. La personalización del umbral con `--fail-on` está planificada para la Fase 3.

---

## Arquitectura

TabularAudit adopta una arquitectura por capas / Clean Architecture con las dependencias apuntando hacia el dominio. La CLI actúa como **composition root**: no contiene lógica de negocio — solo registra implementaciones y ejecuta el caso de uso.

```
                       TabularAudit.Domain
                              |
                              | (depende de)
                     TabularAudit.Application
                        |                  |
                        | (depende de)     | (depende de)
             TabularAudit.Cli     TabularAudit.Infrastructure
            (composition root)   (implementa las abstracciones)
```

- **Domain** no depende de nadie.
- **Application** depende de Domain y define las abstracciones (`IFileReader`, `IRuleLoader`, `IReportWriter`, `IRuleEngine`).
- **Infrastructure** depende de Application y Domain para implementar esas abstracciones.
- **Cli** depende de Application e Infrastructure para componer y ejecutar:

```csharp
services.AddApplication();     // casos de uso + abstracciones
services.AddInfrastructure();  // implementaciones: CSV, Excel, JSON, FileSystem
```

Cada regla implementa `IValidationRule` y se registra con Strategy + Factory: agregar una regla implica crear la clase, registrarla por su `ruleId` y añadir pruebas — sin tocar el núcleo ni la CLI.

---

## Roadmap

| Fase                        | Objetivo                                    | Entregables clave                                                                |
| --------------------------- | ------------------------------------------- | -------------------------------------------------------------------------------- |
| **Fase 0 — Definición** ✅  | Idea → especificación técnica               | Brief · Alcance MVP · Arquitectura · Esquema JSON con settings · Backlog · README |
| **Fase 1 — MVP funcional** ✅ | CLI que valide CSV y Excel con reglas básicas | `validate` · CSV/Excel · reglas + settings · exit codes · tests · samples · alpha/beta/1.0 |
| **Fase 2 — Publicable**     | Repositorio open source profesional         | README (EN+ES) · docs · ejemplos · GitHub Actions · Release `v0.1.0` · CHANGELOG  |
| **Fase 3 — Valor empresarial** | Útil en escenarios reales                | Plantillas (clientes/ventas/pagos/créditos/inventario) · reportes MD/HTML · `--fail-on` |
| **Fase 4 — Evolución**      | Extensiones profesionales                   | API REST · dashboard · NuGet · SQL/PostgreSQL · catálogos externos · conciliación · perfilador |

**Releases internas del MVP:** `v0.1.0-alpha` (CLI + CSV + reglas mínimas + consola + exit codes) → `v0.1.0-beta` (Excel + reporte JSON + catálogo de reglas más completo + settings) → `v0.1.0-rc` (endurecimiento: CI, docs, release checklist) → **`v0.1.0` (esta versión — completa a nivel de funcionalidad, lista para tag)**.

---

## Estado del proyecto

**`v0.1.0` — Fase 1 (MVP funcional): completa a nivel de funcionalidad y endurecida, lista para tag.** CSV y Excel `.xlsx` se validan de extremo a extremo con el catálogo completo de reglas v0.1 (`required_column`, `required`, `email`, `allowed_values`, `unique`, `unique_combination`, `date`, `min`/`max`, `min_length`/`max_length`, `regex`, `number`, `integer`, `decimal`, `boolean`). El build y las tres suites de pruebas (unitarias, integración, golden) corren en cada push/PR mediante GitHub Actions. Ver [docs/release-notes/v0.1.0.md](docs/release-notes/v0.1.0.md) para las notas de release completas y [docs/release-checklist.md](docs/release-checklist.md) para los pasos pendientes antes del tag. **Aún no existe ningún tag ni release en git** — crear uno es una decisión del mantenedor.

La definición de la Fase 0 a continuación sigue siendo la baseline aprobada contra la cual se construyó esta implementación:

| Elemento                    | Estado    |
| --------------------------- | --------- |
| Product Vision              | Aprobada  |
| Problem Statement           | Aprobado  |
| MVP Scope                   | Aprobado  |
| Non-Goals                   | Aprobados |
| Functional Requirements     | Aprobados |
| Non-Functional Requirements | Aprobados |
| CLI Contract                | Aprobado  |
| Rules Schema                | Aprobado  |
| Report Schema               | Aprobado  |
| Architecture                | Aprobada  |
| Testing Strategy            | Aprobada  |
| Roadmap                     | Aprobado  |
| Open Source Checklist       | Aprobado  |

La **Especificación de Producto y Técnica v0.1** congelada es la baseline normativa para toda implementación, prompt y decisión técnica en adelante.

**Fuera del alcance de v0.1 (non-goals):** interfaz web / dashboard, API REST, paquete NuGet publicado, conexión directa a bases de datos, validación contra catálogos externos, corrección automática de datos, formatos adicionales (`.xls`, JSON, Parquet, TSV), reglas en YAML y reportes HTML/Markdown (llegan en fases posteriores).

---

## Contribución

Las contribuciones son bienvenidas. Por favor lee [`CONTRIBUTING.md`](CONTRIBUTING.md) y nuestro [`CODE_OF_CONDUCT.md`](CODE_OF_CONDUCT.md).

- **Issues y PRs:** usa las plantillas provistas.
- **Puertas de calidad:** `dotnet build` + `dotnet test` (unit / integración / golden) se ejecutan en cada push y pull request mediante GitHub Actions.
- **Reglas:** agrega una regla implementando `IValidationRule`, registrándola por su `ruleId` y añadiendo golden tests.

---

## Licencia

Distribuido bajo la **Licencia MIT**. Consulta [`LICENSE`](LICENSE) para más detalles.

---

<sub>Construido con C# y .NET 10 LTS · Validación de calidad de datos para CSV y Excel · Hecho para equipos que importan datos a sistemas críticos.</sub>
