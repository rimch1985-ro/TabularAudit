# TabularAudit — Product & Technical Specification v0.1

**Data Quality Validator for CSV and Excel files**

> *Validate your tabular data before it breaks your business process.*

| Campo | Valor |
|---|---|
| Documento | Product & Technical Specification |
| Versión | v0.1 (Fase 0 — Definición) — **congelada** |
| Estado | Especificación oficial aprobada para implementación del MVP |
| Producto | TabularAudit |
| Tipo de producto | CLI tool open source |
| Plataforma base | .NET 10 (LTS) — `net10.0` |
| Lenguaje | C# |
| Licencia prevista | MIT (a confirmar en Fase 2) |
| Autor / Maintainer | Rolando Iván Medrano Chávez |
| Idioma de este documento | Español (código e identificadores en inglés) |
| Idioma del repositorio público | Inglés (README + docs); español como traducción secundaria |

> **Nota de trazabilidad.** Esta v0.1 incorpora la revisión ejecutiva de la v0.1-draft: corrección de códigos de salida, ajuste de la regla de dependencias, `schemaVersion` desde el inicio, unificación de reglas de columna, bloque `settings` de cultura/formato, promesa de rendimiento realista para Excel, privacidad/redacción de valores y estrategia de releases internas.

---

## Índice

1. [Product Vision](#1-product-vision)
2. [Problem Statement](#2-problem-statement)
3. [Target Users](#3-target-users)
4. [Core Use Cases](#4-core-use-cases)
5. [MVP Scope](#5-mvp-scope)
6. [Non-Goals](#6-non-goals)
7. [Functional Requirements](#7-functional-requirements)
8. [Non-Functional Requirements](#8-non-functional-requirements)
9. [CLI Commands](#9-cli-commands)
10. [Rules Schema](#10-rules-schema)
11. [Report Schema](#11-report-schema)
12. [Architecture](#12-architecture)
13. [Folder Structure](#13-folder-structure)
14. [Testing Strategy](#14-testing-strategy)
15. [Roadmap](#15-roadmap)
16. [Open Source Publishing Checklist](#16-open-source-publishing-checklist)

---

## 1. Product Vision

TabularAudit es una herramienta de línea de comandos (CLI) open source que valida archivos tabulares —CSV y Excel (`.xlsx`)— **antes** de que sean importados a sistemas empresariales, bases de datos o procesos financieros. La validación se define mediante **reglas externas y configurables** (JSON en el MVP, YAML más adelante), no mediante código embebido.

La visión a largo plazo es que TabularAudit sea el **estándar de facto para la validación previa a la importación** en entornos empresariales que dependen de archivos tabulares: un punto de control confiable, auditable y automatizable que se ejecute antes de cargar datos a un ERP, un CRM, un data warehouse o una base de datos transaccional.

El producto se construye desde el inicio con criterios de calidad de software profesional:

- **Separación de responsabilidades** mediante una arquitectura por capas (Clean/Layered Architecture).
- **Motor de reglas extensible**, donde agregar una nueva regla no requiere reescribir el núcleo.
- **Salida legible por humanos y por máquinas** (consola + JSON), pensada para integrarse en pipelines de CI/CD.
- **Procesamiento 100% local** de los datos: sin envío a servicios externos.
- **Documentación clara** que permita entender el producto en menos de dos minutos.

TabularAudit no es una utilidad menor: es una pieza de tooling profesional que demuestra criterio de arquitectura, dominio de datos y comprensión de procesos empresariales/financieros reales.

---

## 2. Problem Statement

En la práctica empresarial, los datos rara vez llegan limpios. Antes de que un archivo tabular entre a un sistema, suele pasar por manos humanas (exportaciones manuales, ediciones en Excel, consolidaciones entre áreas) o por integraciones frágiles entre sistemas heterogéneos. El resultado es que **los archivos que se van a importar contienen errores que solo se descubren cuando ya es tarde**:

- Columnas faltantes, renombradas o en orden inesperado.
- Campos obligatorios vacíos (por ejemplo, un `CustomerId` sin valor).
- Tipos incorrectos: fechas en formatos mixtos, números con separadores locales, texto donde se espera un valor numérico.
- Valores fuera de catálogo (un `Status` con el valor `Suspended` cuando el sistema solo acepta `Active`, `Inactive`, `Blocked`).
- Duplicados en claves que deberían ser únicas.
- Rangos violados (montos negativos, fechas futuras imposibles, cantidades fuera de límite).

Cuando estos errores no se detectan a tiempo, provocan consecuencias costosas: importaciones que fallan a la mitad y dejan la base de datos inconsistente; datos corruptos que sí entran y contaminan reportes y conciliaciones; retrabajo manual para hallar qué filas fallaron; y riesgo financiero y regulatorio cuando los datos afectan créditos, pagos, inventario o reportes contables.

Un agravante específico de la región (Nicaragua, Guatemala y Latinoamérica en general) es la **heterogeneidad cultural de los datos**: un mismo monto puede llegar como `1,250.50`, `1.250,50` o `Q1,250.50`, y una fecha como `07/05/2026` o `2026-05-07`. Un validador serio debe entender esa cultura regional en lugar de asumir un único formato.

Hoy la validación previa suele resolverse con **scripts ad-hoc no reutilizables**, macros de Excel frágiles o revisiones manuales propensas a error. No existe suficiente tooling ligero, portable y configurable orientado específicamente a **validar antes de importar**, con reglas declarativas y salida apta para automatización. **TabularAudit resuelve exactamente ese hueco.**

---

## 3. Target Users

### 3.1 Analistas de datos y de negocio
Preparan o reciben archivos para cargarlos a sistemas. Necesitan verificar rápidamente que un archivo cumple las reglas esperadas sin escribir código. Habilidad técnica media.

### 3.2 Desarrolladores e ingenieros de integración
Construyen procesos ETL/ELT, integraciones o pipelines de importación. Necesitan un paso de validación reproducible invocable desde scripts y CI/CD, con código de salida distinto de cero cuando hay errores. Habilidad técnica alta.

### 3.3 Consultores y equipos de implementación de ERP/sistemas
Migran datos hacia sistemas empresariales. Necesitan definir reglas por dataset (clientes, productos, pagos, créditos, inventario) y ejecutarlas repetidamente contra archivos de distintos clientes. Habilidad técnica media-alta.

### 3.4 Equipos financieros y de operaciones
Responsables de cargas de pagos, conciliaciones, catálogos o movimientos contables. Necesitan garantizar que un archivo cumple reglas de negocio antes de procesarlo. Habilidad técnica media.

---

## 4. Core Use Cases

| ID | Caso de uso | Actor | Resultado esperado |
|---|---|---|---|
| UC-1 | Validar un CSV contra reglas | Analista / Desarrollador | Reporte con hallazgos por severidad |
| UC-2 | Validar un Excel `.xlsx` contra reglas | Analista / Consultor | Reporte con hallazgos por severidad |
| UC-3 | Verificar estructura (columnas requeridas/prohibidas) | Consultor de ERP | Detección de columnas faltantes/prohibidas |
| UC-4 | Reglas de negocio por celda (tipos, catálogos, rangos) | Equipo financiero | Valores inválidos detectados fila por fila |
| UC-5 | Detectar duplicados por columna o combinación | Analista de datos | Lista de claves duplicadas |
| UC-6 | Generar reporte JSON exportable | Desarrollador | Archivo JSON para consumo por otros procesos |
| UC-7 | Integrar la validación en un pipeline de CI/CD | Ingeniero de integración | Exit code `1` cuando hay errores de datos |
| UC-8 | Ejecutar la misma plantilla contra varios archivos | Consultor | Validación consistente y repetible |

### Flujo principal (UC-1 / UC-2)

```
1. tabular-audit validate <archivo> --rules <reglas.json>
2. Valida los argumentos de entrada.
3. Lee el archivo (CSV o Excel) aplicando settings de cultura/formato y normaliza los encabezados.
4. Carga y valida el archivo de reglas (incluyendo schemaVersion).
5. Ejecuta las validaciones estructurales, de celda y de conjunto.
6. Clasifica cada hallazgo por severidad (error / warning / info).
7. Muestra un resumen legible en consola.
8. Genera un reporte JSON en la ruta de salida (con redacción opcional de valores).
9. Devuelve un código de salida acorde al resultado (0 / 1 / 2).
```

---

## 5. MVP Scope

El MVP (v0.1) debe ser **pequeño pero profesional**: una base sólida, portable y ejecutable con ejemplos reales.

| Área | Funcionalidad incluida en el MVP |
|---|---|
| Entrada | Leer archivos CSV (con `settings` de delimitador/encoding) |
| Entrada | Leer archivos Excel `.xlsx` (hoja seleccionable) |
| Reglas | Cargar reglas desde JSON con `schemaVersion` |
| Settings | Cultura, encabezados, valores vacíos y opciones CSV |
| Estructura | Validar columnas requeridas (`required_column`) |
| Datos | Validar campos obligatorios (`required`) |
| Tipos | Validar texto, número, entero, decimal, fecha, booleano |
| Valores | Validar valores permitidos (`allowed_values`) |
| Números | Validar mínimos y máximos (`min` / `max`) |
| Duplicados | Detectar duplicados por columna o combinación |
| Severidad | Clasificar hallazgos: `error`, `warning`, `info` |
| Salida | Resumen en consola + reporte JSON |
| Códigos | Exit codes `0` / `1` / `2` |
| DX | Mensajes claros y accionables |
| QA | Pruebas unitarias del motor de reglas + golden file tests + samples |

### Comando principal del MVP

```bash
tabular-audit validate customers.xlsx --rules customers-rules.json
tabular-audit validate customers.csv  --rules customers-rules.json
```

### Releases internas del MVP

Para reducir riesgo y mantener avance visible en GitHub, el MVP se libera en tres hitos:

| Versión | Objetivo |
|---|---|
| `v0.1.0-alpha` | CLI + lectura CSV + reglas mínimas + salida en consola + exit codes |
| `v0.1.0-beta` | Lectura Excel `.xlsx` + reporte JSON + catálogo de reglas más completo + settings |
| `v0.1.0` | MVP completo publicable (docs, samples, GitHub Actions, golden tests) |

---

## 6. Non-Goals

Para mantener el MVP enfocado, quedan explícitamente **fuera** de v0.1:

- ❌ **Interfaz web / dashboard.** El MVP es exclusivamente CLI.
- ❌ **API REST.** Sin servicio HTTP en v0.1.
- ❌ **Librería NuGet publicada.** La reutilización como biblioteca llega en fases posteriores.
- ❌ **Conexión directa a bases de datos** (SQL Server / PostgreSQL).
- ❌ **Validación contra catálogos externos.** Los catálogos permitidos se definen dentro del archivo de reglas.
- ❌ **Corrección/transformación automática de datos.** TabularAudit **detecta y reporta**, no modifica el archivo de origen.
- ❌ **Formatos adicionales** (`.xls` heredado, JSON, Parquet, TSV). Solo CSV y `.xlsx` en v0.1.
- ❌ **Reglas en YAML** (JSON primero) y **reportes HTML/Markdown** (llegan en Fase 3).
- ❌ **Ejecución de macros o fórmulas de Excel.** Se leen valores, nunca se ejecuta código del archivo.
- ❌ **Motor de conciliación, comparación entre archivos o perfilado automático** (Fase 4).
- ❌ **Internacionalización de los mensajes de la CLI** (los mensajes salen en un solo idioma; la cultura de *datos* sí es configurable).

---

## 7. Functional Requirements

### FR-1 — Lectura de archivos
- **FR-1.1** Leer CSV con encabezado en la primera fila, respetando `settings.csv` (delimitador, encoding).
- **FR-1.2** Leer Excel `.xlsx`; hoja por defecto la primera, seleccionable con `--sheet`.
- **FR-1.3** Normalizar encabezados según `settings.headers` (trim; comparación insensible a mayúsculas configurable).
- **FR-1.4** Manejar archivos inexistentes con mensaje claro (exit code `2`).
- **FR-1.5** Rechazar formatos no soportados con mensaje claro (exit code `2`).
- **FR-1.6** Si la hoja indicada con `--sheet` no existe, error claro y exit code `2`.
- **FR-1.7** Si el archivo Excel está protegido con contraseña, error claro y exit code `2`.
- **FR-1.8** No ejecutar macros ni fórmulas: se leen valores calculados/visibles, nunca se evalúa código embebido.

### FR-2 — Carga de reglas
- **FR-2.1** Cargar reglas desde JSON indicado con `--rules`.
- **FR-2.2** Validar la estructura del archivo de reglas (incluyendo `schemaVersion`) y reportar errores de esquema legibles (exit code `2`).
- **FR-2.3** Cada regla declara su `severity` (`error` / `warning` / `info`); por defecto `error`.
- **FR-2.4** Cada regla puede declarar un `id` estable para trazabilidad en el reporte.

### FR-3 — Validación estructural
- **FR-3.1** `required_column`: la columna debe existir.
- **FR-3.2** `forbidden_column`: la columna no debería venir en el archivo.
- **FR-3.3** `min_columns` / `max_columns`: número mínimo/máximo de columnas.

### FR-4 — Validación por celda
- **FR-4.1** `required`: el valor no puede estar vacío (según `settings.values.emptyValues`).
- **FR-4.2** Tipos: `string`, `number`, `integer`, `decimal`, `date`, `boolean` (interpretados según `settings.culture`).
- **FR-4.3** `email`: formato de correo válido.
- **FR-4.4** `allowed_values`: pertenencia a un catálogo permitido.
- **FR-4.5** `min` / `max`: límites numéricos.
- **FR-4.6** `min_length` / `max_length`: longitudes de cadena.
- **FR-4.7** `regex`: coincidencia con una expresión regular.
- **FR-4.8** `date` acepta un `format` explícito (por ejemplo `yyyy-MM-dd`), con `settings.culture` como respaldo.

### FR-5 — Validación de conjunto
- **FR-5.1** `unique`: los valores de una columna no deben repetirse.
- **FR-5.2** `unique_combination`: una combinación de columnas no debe repetirse.
- **FR-5.3** `row_count_min` / `row_count_max` (post-MVP).

### FR-6 — Clasificación de hallazgos
- **FR-6.1** Cada hallazgo registra: `id` de regla, severidad, columna, fila (si aplica), valor problemático y descripción.
- **FR-6.2** Resultado global `PASSED` si no hay hallazgos `error`; en caso contrario `FAILED`.

### FR-7 — Reportería
- **FR-7.1** Resumen en consola: archivo, reglas, filas/columnas, resultado, conteos por severidad y top de hallazgos.
- **FR-7.2** Reporte JSON con todos los hallazgos y metadatos.
- **FR-7.3** Reportar la ruta del JSON generado.
- **FR-7.4** Opción `--redact-values` para reemplazar valores sensibles por `***REDACTED***` en el reporte.

### FR-8 — Códigos de salida
> **Nota:** este comportamiento es parte del MVP, no de una fase posterior. Lo que se difiere a Fase 3 es únicamente la personalización del umbral con `--fail-on`.

| Código | Significado |
|---|---|
| `0` | Validación ejecutada y **sin errores** de datos (`PASSED`) |
| `1` | Validación ejecutada **con errores** de datos (`FAILED`) |
| `2` | **Error técnico o de ejecución** (archivo inexistente, hoja/contraseña, reglas inválidas, formato no soportado) |

- **FR-8.1** Por defecto, los hallazgos `error` provocan exit code `1`; los `warning` **no** provocan fallo.
- **FR-8.2** (Fase 3) `--fail-on <error|warning>` permite bajar el umbral para que también los `warning` provoquen exit code `1`.

---

## 8. Non-Functional Requirements

| Categoría | Requisito |
|---|---|
| **Portabilidad** | Windows, Linux y macOS (runtime .NET 10). Binarios self-contained en GitHub Releases. |
| **Rendimiento (CSV)** | CSV debe procesarse en **streaming** cuando sea posible. Target del MVP: hasta ~100k filas en segundos. |
| **Rendimiento (Excel)** | Excel `.xlsx` debe procesarse de forma eficiente, evitando cargas innecesarias, pero el MVP puede establecer **límites razonables de tamaño**. El target de 100k filas para Excel se **valida contra samples representativos** antes de comprometerse. |
| **Memoria** | Preferir lectura fila a fila; no cargar el archivo completo en memoria cuando la librería lo permita. |
| **Privacidad** | TabularAudit procesa archivos **localmente** y **no envía datos a servicios externos**. `--redact-values` permite ocultar valores sensibles en el reporte. |
| **Seguridad** | No ejecutar contenido del archivo de reglas como código (JSON tratado solo como datos). No ejecutar macros/fórmulas de Excel. |
| **Usabilidad (DX)** | Comprensible en menos de 2 minutos. Ayuda integrada (`--help`). Errores accionables. |
| **Mantenibilidad** | Arquitectura por capas; sin lógica de negocio en la CLI. Motor extensible sin tocar el núcleo. |
| **Testabilidad** | Motor de reglas y casos de uso con pruebas unitarias; lectores con pruebas de integración; reporte con golden file tests. |
| **Confiabilidad** | Manejo de errores explícito; nunca lanzar excepciones sin controlar. |
| **Extensibilidad** | Nuevas reglas se registran mediante Strategy + Factory. |
| **Trazabilidad** | Cada hallazgo rastreable a una fila, columna e `id` de regla concretos. |
| **Determinismo** | Misma entrada + mismas reglas + mismos settings ⇒ mismo reporte. |

---

## 9. CLI Commands

### 9.1 `validate`

```
tabular-audit validate <file> --rules <rules-file> [opciones]
```

| Elemento | Requerido | Descripción |
|---|---|---|
| `<file>` | Sí | Ruta del archivo a validar (`.csv` o `.xlsx`) |
| `--rules <path>` | Sí | Ruta del archivo de reglas JSON |
| `--output <path>` | No | Ruta del reporte JSON (por defecto `./reports/<archivo>-audit-report.json`) |
| `--format <console\|json>` | No | Formato de salida (por defecto ambos) |
| `--sheet <name>` | No | Nombre de la hoja de Excel (por defecto la primera) |
| `--redact-values` | No | Oculta valores sensibles en el reporte (`***REDACTED***`) |
| `--help` | No | Muestra la ayuda del comando |

**Opciones planificadas (Fase 3):**

| Opción | Descripción |
|---|---|
| `--fail-on <error\|warning>` | Umbral de severidad que provoca exit code `1` |
| `--report-format <json\|md\|html>` | Formato del reporte exportado |
| `--quiet` / `--verbose` | Nivel de detalle en consola |

### 9.2 Ejemplos

```bash
tabular-audit validate customers.xlsx --rules customers-rules.json
tabular-audit validate customers.csv  --rules customers-rules.json --output ./out/report.json
tabular-audit validate payments.csv   --rules payments-rules.json --redact-values
tabular-audit validate --help
```

---

## 10. Rules Schema

### 10.1 Principio de diseño: **todo es regla**

Para mantener el motor uniforme y extensible, **no existe un bloque `requiredColumns` separado**. La obligatoriedad de una columna se expresa como una regla `required_column` más dentro de `rules`. Esto elimina la duplicación de responsabilidades y hace que agregar/quitar validaciones sea siempre la misma operación.

Cada regla lleva un `id` estable (para trazabilidad en el reporte) y una `severity`.

### 10.2 Estructura general (MVP, JSON) con `schemaVersion` y `settings`

```json
{
  "schemaVersion": "0.1",
  "dataset": "Customers",
  "settings": {
    "culture": "es-NI",
    "headers": {
      "trim": true,
      "caseSensitive": false
    },
    "values": {
      "trim": true,
      "emptyValues": ["", "NULL", "N/A", "-"]
    },
    "csv": {
      "delimiter": ",",
      "encoding": "utf-8"
    }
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

### 10.3 Campos del esquema

| Campo | Nivel | Tipo | Descripción |
|---|---|---|---|
| `schemaVersion` | Raíz | string | Versión del formato de reglas (obligatorio desde v0.1) |
| `dataset` | Raíz | string | Nombre lógico del dataset (informativo) |
| `settings` | Raíz | object | Cultura y opciones de formato/lectura (ver 10.4) |
| `rules` | Raíz | object[] | Lista de reglas a aplicar |
| `id` | Regla | string | Identificador estable de la regla (aparece en el reporte) |
| `rule` | Regla | string | Identificador del tipo de regla (ver catálogo) |
| `column` | Regla | string | Columna objetivo (reglas de celda/columna) |
| `columns` | Regla | string[] | Columnas objetivo (para `unique_combination`) |
| `severity` | Regla | enum | `error` \| `warning` \| `info` (por defecto `error`) |
| `values` | Regla | any[] | Catálogo permitido (para `allowed_values`) |
| `format` | Regla | string | Formato de fecha (para `date`) |
| `min` / `max` | Regla | number | Límites numéricos |
| `minLength` / `maxLength` | Regla | number | Límites de longitud |
| `pattern` | Regla | string | Expresión regular (para `regex`) |

### 10.4 Bloque `settings` (cultura y formato de datos)

| Campo | Descripción | Ejemplo |
|---|---|---|
| `culture` | Cultura regional para interpretar números y fechas | `es-NI`, `es-GT`, `en-US` |
| `headers.trim` | Recortar espacios en encabezados | `true` |
| `headers.caseSensitive` | Comparación de encabezados sensible a mayúsculas | `false` |
| `values.trim` | Recortar espacios en los valores de celda | `true` |
| `values.emptyValues` | Cadenas consideradas como "vacío" | `["", "NULL", "N/A", "-"]` |
| `csv.delimiter` | Delimitador de campos CSV | `,` o `;` |
| `csv.encoding` | Codificación del archivo CSV | `utf-8`, `latin1` |

> Esto permite manejar correctamente montos como `1,250.50` vs `1.250,50` o `Q1,250.50`, y fechas `07/05/2026` vs `2026-05-07`, según la cultura declarada.

### 10.5 Catálogo de reglas

**Reglas estructurales**

| Regla | Descripción |
|---|---|
| `required_column` | La columna debe existir |
| `forbidden_column` | La columna no debería venir en el archivo |
| `min_columns` | Mínimo de columnas esperado |
| `max_columns` | Máximo de columnas permitido |

**Reglas por celda**

| Regla | Descripción | Regla | Descripción |
|---|---|---|---|
| `required` | No puede estar vacío | `regex` | Cumple una expresión regular |
| `string` | Debe ser texto | `allowed_values` | Dentro de catálogo permitido |
| `number` | Debe ser numérico | `min` | Valor mínimo |
| `integer` | Debe ser entero | `max` | Valor máximo |
| `decimal` | Debe ser decimal | `min_length` | Longitud mínima |
| `date` | Fecha válida (admite `format`) | `max_length` | Longitud máxima |
| `boolean` | Debe ser booleano | `email` | Formato de correo |

**Reglas de conjunto**

| Regla | Descripción |
|---|---|
| `unique` | Una columna no debe repetirse |
| `unique_combination` | Una combinación de columnas no debe repetirse |
| `row_count_min` | Mínimo de filas esperado (post-MVP) |
| `row_count_max` | Máximo de filas permitido (post-MVP) |

---

## 11. Report Schema

### 11.1 Salida en consola (ejemplo)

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
  [ERROR] (email-column)    Missing required column: Email
  [ERROR] (customerid-unique) Duplicate CustomerId found: CUST-00045
  [WARNING] (email-format)  Invalid email format at row 28: john.doe@
  [ERROR] (status-catalog)  Invalid Status at row 104: Suspended

Report generated:
  ./reports/customers-audit-report.json

Exit code: 1
```

### 11.2 Reporte JSON (esquema)

```json
{
  "tool": "TabularAudit",
  "version": "0.1.0",
  "schemaVersion": "0.1",
  "generatedAt": "2026-07-07T22:54:00-06:00",
  "input": {
    "file": "customers.xlsx",
    "rulesFile": "customers-rules.json",
    "dataset": "Customers",
    "culture": "es-NI",
    "redacted": false
  },
  "summary": {
    "result": "FAILED",
    "exitCode": 1,
    "rowsAnalyzed": 1250,
    "columnsAnalyzed": 8,
    "findings": { "error": 12, "warning": 7, "info": 0, "total": 19 }
  },
  "findings": [
    {
      "id": "email-column",
      "severity": "error",
      "ruleId": "required_column",
      "column": "Email",
      "row": null,
      "value": null,
      "message": "Missing required column: Email"
    },
    {
      "id": "customerid-unique",
      "severity": "error",
      "ruleId": "unique",
      "column": "CustomerId",
      "row": 45,
      "value": "CUST-00045",
      "message": "Duplicate CustomerId found: CUST-00045"
    },
    {
      "id": "email-format",
      "severity": "warning",
      "ruleId": "email",
      "column": "Email",
      "row": 28,
      "value": "***REDACTED***",
      "message": "Invalid email format"
    }
  ]
}
```

### 11.3 Campos del reporte

| Campo | Descripción |
|---|---|
| `tool` / `version` / `schemaVersion` | Identificación de la herramienta y del formato de reglas |
| `generatedAt` | Timestamp ISO 8601 con offset local |
| `input` | Metadatos de entrada (archivo, reglas, dataset, cultura, si hubo redacción) |
| `summary.result` / `summary.exitCode` | `PASSED`/`FAILED` y código de salida (`0`/`1`) |
| `summary.rowsAnalyzed` / `columnsAnalyzed` | Conteos |
| `summary.findings` | Conteos por severidad y total |
| `findings[]` | Detalle de cada hallazgo (`id` de regla, severidad, tipo de regla, columna, fila, valor, mensaje) |

---

## 12. Architecture

TabularAudit adopta una **arquitectura por capas / Clean Architecture** con la dependencia apuntando hacia el dominio. La CLI actúa como **composition root**: no contiene lógica de negocio, solo registra implementaciones y ejecuta el caso de uso.

### 12.1 Regla de dependencias (corregida)

- **`Domain`** no depende de nadie.
- **`Application`** depende de `Domain` y define las **abstracciones** (`IFileReader`, `IRuleLoader`, `IReportWriter`, `IRuleEngine`).
- **`Infrastructure`** depende de `Application` y `Domain` para **implementar** esas abstracciones.
- **`Cli`** depende de `Application` e `Infrastructure` para **componer y ejecutar** (composition root).

```
                TabularAudit.Domain
                        ▲
                        │
              TabularAudit.Application
                 ▲                ▲
                 │                │
      TabularAudit.Cli   TabularAudit.Infrastructure
      (composition root)  (implementa las abstracciones)
```

En la CLI, la composición se registra así:

```csharp
services.AddApplication();      // casos de uso + abstracciones
services.AddInfrastructure();   // implementaciones: CSV, Excel, JSON, FileSystem
```

### 12.2 Módulos conceptuales

- **CLI Layer** — recibe `tabular-audit validate <file> --rules <rules-file>`, valida argumentos, registra dependencias (composition root), invoca el caso de uso y presenta el resultado. Sin lógica de negocio.
- **Application Layer** — `ValidateTabularFileUseCase` coordina: leer archivo, cargar reglas, ejecutar validaciones, generar reporte y devolver resultado. **Define** las abstracciones que la infraestructura implementa.
- **Domain Layer** — conceptos: `AuditRule`, `AuditFinding`, `AuditReport`, `Severity`, `ColumnDefinition`, `TabularRow`, `ValidationResult`, `AuditSettings`. Sin dependencias externas.
- **Infrastructure Layer** — detalles técnicos: leer CSV/Excel, cargar reglas JSON, escribir reportes, acceder al sistema de archivos.

### 12.3 Motor de reglas (extensibilidad)

Cada regla implementa `IValidationRule` y se registra con un patrón **Strategy + Factory**. Agregar una regla implica: (1) crear la clase, (2) registrarla por su `ruleId` en la fábrica, (3) añadir sus pruebas — sin tocar el núcleo del motor ni la CLI.

### 12.4 Dependencias técnicas sugeridas

| Necesidad | Enfoque sugerido |
|---|---|
| Parseo de CLI | `System.CommandLine` (o alternativa madura) |
| Lectura CSV | Librería dedicada de parsing CSV robusta (streaming) |
| Lectura Excel `.xlsx` | Lector de `.xlsx` sin dependencia de Office instalado |
| Serialización JSON | `System.Text.Json` |
| Inyección de dependencias | `Microsoft.Extensions.DependencyInjection` |
| Testing | `xUnit` + `FluentAssertions` |

> Las librerías concretas de CSV y Excel se elegirán en implementación priorizando licencias permisivas (MIT/Apache), sin dependencias nativas del sistema, y validando el comportamiento de memoria/streaming de Excel contra samples reales.

---

## 13. Folder Structure

```
TabularAudit/
├── src/
│   ├── TabularAudit.Cli/            Commands/ · Program.cs · DependencyInjection.cs
│   ├── TabularAudit.Application/    UseCases/ · Rules/ · Validation/ · Reports/ · Abstractions/
│   ├── TabularAudit.Domain/         Entities/ · ValueObjects/ · Enums/ · Errors/
│   └── TabularAudit.Infrastructure/ Csv/ · Excel/ · Json/ · FileSystem/
├── tests/
│   ├── TabularAudit.UnitTests/
│   ├── TabularAudit.IntegrationTests/
│   └── TabularAudit.GoldenTests/    (input + rules → expected-report.json)
├── samples/
│   ├── customers.csv · customers.xlsx · customers-rules.json
├── docs/                            (inglés preferentemente)
│   ├── architecture.md · rules-schema.md · roadmap.md
│   └── es/                          (traducciones en español, opcional)
├── README.md                        (inglés)
├── README.es.md                     (español)
├── LICENSE · CONTRIBUTING.md · CODE_OF_CONDUCT.md · CHANGELOG.md · .gitignore · .editorconfig
```

---

## 14. Testing Strategy

| Nivel | Alcance | Herramienta | Cobertura objetivo |
|---|---|---|---|
| **Unitarias** | Motor de reglas, cada `IValidationRule`, casos de uso (mocks) | xUnit + FluentAssertions | Alta (crítico) |
| **Integración** | Lectores CSV/Excel, carga de reglas, escritura de reporte | xUnit sobre `samples` | Media-alta |
| **Golden file** | `sample input` + `rules` ⇒ `expected-report.json` (el formato de salida no cambia por accidente) | xUnit + comparación de JSON | Alta en el contrato de salida |
| **End-to-end (post-MVP)** | Ejecución completa de `validate` sobre samples (salida + exit code) | Tests de proceso CLI | Media |

### Casos de prueba representativos

| Caso | Entrada | Resultado esperado |
|---|---|---|
| Columna requerida ausente | Archivo sin `Email` | `error` `required_column`, exit `1` |
| Campo obligatorio vacío | `CustomerId` vacío en fila N | `error` `required` en fila N, exit `1` |
| Valor fuera de catálogo | `Status = Suspended` | `error` `allowed_values`, exit `1` |
| Fecha inválida | `CreatedAt = 2026-13-40` | `error` `date`, exit `1` |
| Duplicado en clave única | `CustomerId` repetido | `error` `unique`, exit `1` |
| Email mal formado | `john.doe@` | `warning` `email` (no cambia exit por defecto) |
| Número con cultura es-NI | `1.250,50` con `culture=es-NI` | Interpretado como 1250.50 (válido) |
| Archivo válido | Todos los datos correctos | `PASSED`, exit `0` |
| Hoja inexistente | `--sheet NoExiste` | Error de ejecución, exit `2` |
| Excel con contraseña | Archivo protegido | Error claro, exit `2` |
| Archivo inexistente | Ruta inválida | Error de ejecución, exit `2` |

Desde Fase 2, GitHub Actions ejecuta `dotnet build` + `dotnet test` (incluyendo golden tests) en cada push y pull request.

---

## 15. Roadmap

| Fase | Objetivo | Entregables clave |
|---|---|---|
| **Fase 0 — Definición** | Idea → especificación técnica | Brief · Alcance MVP · Arquitectura · Esquema JSON con settings · Backlog · README preliminar *(esta spec la cierra)* |
| **Fase 1 — MVP funcional** | CLI que valide CSV y Excel con reglas básicas | `validate` · CSV/Excel · reglas JSON + settings · validaciones · consola + JSON · exit codes · tests (unit/integración/golden) · samples · releases alpha/beta/1.0 |
| **Fase 2 — Publicable** | Repositorio open source profesional | README (EN + ES) · docs · ejemplos · GitHub Actions · Release `v0.1.0` · CHANGELOG · CONTRIBUTING · LICENSE |
| **Fase 3 — Valor empresarial** | Útil en escenarios reales | Plantillas (clientes/ventas/pagos/créditos/inventario) · reportes MD/HTML · `--fail-on <error\|warning>` |
| **Fase 4 — Evolución** | Extensiones profesionales | API REST · dashboard · NuGet · SQL/PostgreSQL · catálogos externos · comparación entre archivos · conciliación · perfilador · generador de reglas |

### Backlog inicial (Fase 1)

| ID | Historia | Prioridad | ID | Historia | Prioridad |
|---|---|---|---|---|---|
| TA-001 | Solución base | Alta | TA-016 | Detectar duplicados | Alta |
| TA-002 | Estructura por capas | Alta | TA-017 | Resumen en consola | Alta |
| TA-003 | Comando `validate` | Alta | TA-018 | Reporte JSON | Alta |
| TA-004 | Validar argumentos | Alta | TA-019 | Clasificar por severidad | Alta |
| TA-005 | Ayuda de comandos | Media | TA-020 | Exit codes 0/1/2 | Alta |
| TA-006 | Leer CSV (streaming) | Alta | TA-021 | Bloque `settings` (cultura/CSV/vacíos) | Alta |
| TA-007 | Leer Excel `.xlsx` | Alta | TA-022 | `--redact-values` | Media |
| TA-008 | Normalizar encabezados | Alta | TA-023 | Pruebas unitarias | Alta |
| TA-009 | Archivos/hoja/contraseña inexistentes | Alta | TA-024 | Golden file tests | Alta |
| TA-010 | Formatos no soportados | Media | TA-025 | README (EN + ES) | Alta |
| TA-011 | Cargar reglas JSON + `schemaVersion` | Alta | TA-026 | Ejemplos en `/samples` | Alta |
| TA-012 | `required_column` (unificado) | Alta | TA-027 | GitHub Actions | Media |
| TA-013 | Campos obligatorios | Alta | TA-028 | Release `v0.1.0-alpha` | Media |
| TA-014 | Tipos básicos (con cultura) | Alta | TA-029 | Release `v0.1.0-beta` | Media |
| TA-015 | Valores permitidos | Alta | TA-030 | Release `v0.1.0` | Media |

---

## 16. Open Source Publishing Checklist

### Documentación
- [ ] `README.md` completo en **inglés**: qué es, para qué sirve, instalación, ejemplo de uso y de salida.
- [ ] `README.es.md` (traducción en español).
- [ ] `docs/architecture.md` · `docs/rules-schema.md` · `docs/roadmap.md`.
- [ ] Capturas o bloques de ejemplo de la salida de consola.

### Legales y comunidad
- [ ] `LICENSE` (MIT recomendada) · `CONTRIBUTING.md` · `CODE_OF_CONDUCT.md`.
- [ ] `CHANGELOG.md` siguiendo *Keep a Changelog*.
- [ ] Plantillas de Issues y Pull Requests.

### Calidad e ingeniería
- [ ] `.gitignore` para .NET · `.editorconfig` con estilo consistente.
- [ ] `<TargetFramework>net10.0</TargetFramework>` en los `.csproj`.
- [ ] GitHub Actions: build + test (unit/integración/golden) en push/PR.
- [ ] Análisis estático / warnings tratados como errores (recomendado).

### Distribución y posicionamiento
- [ ] Binarios self-contained (Windows/Linux/macOS) en GitHub Releases · tags `v0.1.0-alpha`, `-beta`, `v0.1.0`.
- [ ] Ejemplos ejecutables en `samples/` · instrucciones reproducibles.
- [ ] Topics: `data-quality`, `validation`, `csv`, `excel`, `dotnet`, `cli`.
- [ ] Frase de valor visible: *Validate your tabular data before it breaks your business process.*
- [ ] Badge/nota: *Built with C# and .NET 10 LTS.*

---

## Próximo entregable recomendado

Con esta especificación **congelada** (Fase 0), los siguientes entregables lógicos son:

1. **`README.md` preliminar** (inglés) + `README.es.md`, derivados de este documento.
2. **Estructura del repositorio** (esqueleto de carpetas y proyectos `.csproj` con `net10.0` y la regla de dependencias correcta).
3. **Prompts para Codex** orientados a implementar el backlog de la Fase 1.
4. **Primera implementación** del comando `validate` con lectura CSV, `settings` y motor de reglas mínimo.

---

*Fuente sobre la plataforma base: [.NET 10 es una versión LTS lanzada el 11 de noviembre de 2025, soportada hasta noviembre de 2028](https://devblogs.microsoft.com/dotnet/announcing-dotnet-10/) — [Política de soporte oficial de .NET (Microsoft Learn)](https://learn.microsoft.com/en-us/dotnet/core/releases-and-support).*
