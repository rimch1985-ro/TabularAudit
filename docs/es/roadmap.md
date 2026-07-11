# Roadmap

| Fase | Objetivo | Entregables clave |
| --- | --- | --- |
| **Fase 0 — Definición** ✅ | Idea → especificación técnica | Brief · Alcance MVP · Arquitectura · Esquema JSON con settings · Backlog · README |
| **Fase 1 — MVP funcional** | CLI que valide CSV y Excel con reglas básicas | `validate` · CSV/Excel · reglas JSON + settings · exit codes · tests · samples · releases alpha/beta/1.0 |
| **Fase 2 — Publicable** | Repositorio open source profesional | README (EN + ES) · docs · ejemplos · GitHub Actions · Release `v0.1.0` · CHANGELOG |
| **Fase 3 — Valor empresarial** | Útil en escenarios reales | Plantillas (clientes/ventas/pagos/créditos/inventario) · reportes MD/HTML · `--fail-on` |
| **Fase 4 — Evolución** | Extensiones profesionales | API REST · dashboard · NuGet · SQL/PostgreSQL · catálogos externos · conciliación · perfilador |

**Releases internas del MVP:** `v0.1.0-alpha` (CLI + CSV + reglas mínimas + consola + exit codes) → `v0.1.0-beta` (Excel + reporte JSON + catálogo de reglas más completo + settings) → `v0.1.0` (MVP publicable con docs, samples, GitHub Actions, golden tests).

## Backlog de la Fase 1

| ID | Historia | Prioridad | ID | Historia | Prioridad |
| --- | --- | --- | --- | --- | --- |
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

Ver la [Especificación de Producto y Técnica v0.1](../../TabularAudit-Spec-v0.1.md) completa para el detalle de requisitos funcionales y no funcionales detrás de cada elemento.
