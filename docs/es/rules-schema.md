# Esquema de Reglas

## Principio de diseño: todo es regla

Para mantener el motor uniforme y extensible, no existe un bloque `requiredColumns` separado. La obligatoriedad de una columna se expresa como una regla `required_column` más dentro de `rules`, igual que cualquier otra. Esto elimina la duplicación de responsabilidades y hace que agregar/quitar validaciones sea siempre la misma operación.

Cada regla lleva un `id` estable (para trazabilidad en el reporte) y una `severity`.

## Estructura (MVP, JSON) con `schemaVersion` y `settings`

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

## Campos del esquema

| Campo | Nivel | Tipo | Descripción |
| --- | --- | --- | --- |
| `schemaVersion` | Raíz | string | Versión del formato de reglas (obligatorio desde v0.1) |
| `dataset` | Raíz | string | Nombre lógico del dataset (informativo) |
| `settings` | Raíz | object | Cultura y opciones de formato/lectura (ver abajo) |
| `rules` | Raíz | object[] | Lista de reglas a aplicar |
| `id` | Regla | string | Identificador estable de la regla (aparece en el reporte) |
| `rule` | Regla | string | Identificador del tipo de regla (ver catálogo) |
| `column` | Regla | string | Columna objetivo (reglas de celda/columna) |
| `columns` | Regla | string[] | Columnas objetivo (para `unique_combination`) |
| `severity` | Regla | enum | `error` \| `warning` \| `info` (por defecto `error`) |
| `values` | Regla | any[] | Catálogo permitido (para `allowed_values`) |
| `format` | Regla | string | Formato de fecha (para `date`) |
| `min` / `max` | Regla | number | Límites numéricos |
| `minLength` / `maxLength` | Regla | number | Límites de longitud (parámetros usados por las reglas `min_length` / `max_length` — ver nota) |
| `pattern` | Regla | string | Expresión regular (para `regex`) |

> **Nota de nomenclatura:** `min_length` y `max_length` (snake_case) son **identificadores del tipo de regla** — el valor del campo `rule`, por ejemplo `"rule": "min_length"`. `minLength` y `maxLength` (camelCase) son **nombres de parámetro/propiedad** que lleva un objeto de regla (aquí, y en cualquier DTO de implementación) con el límite numérico de esa regla. No son intercambiables, y ninguno de los dos es el `ruleId`: el `id` de una regla es su propio identificador estable (por ejemplo `"id": "name-min-length"`), independiente de ambos.

## Bloque `settings` (cultura y formato de datos)

| Campo | Descripción | Ejemplo |
| --- | --- | --- |
| `culture` | Cultura regional para interpretar números y fechas | `es-NI`, `es-GT`, `en-US` |
| `headers.trim` | Recortar espacios en encabezados | `true` |
| `headers.caseSensitive` | Comparación de encabezados sensible a mayúsculas | `false` |
| `values.trim` | Recortar espacios en los valores de celda | `true` |
| `values.emptyValues` | Cadenas consideradas como "vacío" (comparación insensible a mayúsculas: `"NULL"`, `"null"` y `"Null"` son el mismo marcador) | `["", "NULL", "N/A", "-"]` |
| `csv.delimiter` | Delimitador de campos CSV | `,` o `;` |
| `csv.encoding` | Codificación del archivo CSV | `utf-8`, `latin1` |

TabularAudit usa `CultureInfo` de .NET mediante `settings.culture`, por lo que los separadores decimales/de miles y el análisis de fechas siguen la cultura seleccionada. Por ejemplo, `en-US` y el `es-NI` definido por .NET suelen interpretar `1,250.50` como mil doscientos cincuenta con cincuenta. **Los separadores exactos de una cultura dada provienen de los datos propios de `CultureInfo` de .NET, no de una suposición sobre lo que esa cultura "debería" usar** — ver las notas de `min`/`max`/`date` más abajo.

## Catálogo de reglas

**Reglas estructurales**

| Regla | Descripción |
| --- | --- |
| `required_column` | La columna debe existir |
| `forbidden_column` | La columna no debería venir en el archivo |
| `min_columns` | Mínimo de columnas esperado |
| `max_columns` | Máximo de columnas permitido |

**Reglas por celda**

| Regla | Descripción | Regla | Descripción |
| --- | --- | --- | --- |
| `required` | No puede estar vacío | `regex` | Cumple una expresión regular |
| `string` | Debe ser texto | `allowed_values` | Dentro de catálogo permitido |
| `number` | Debe ser numérico | `min` | Valor mínimo |
| `integer` | Debe ser entero | `max` | Valor máximo |
| `decimal` | Debe ser decimal | `min_length` | Longitud mínima |
| `date` | Fecha válida (admite `format`) | `max_length` | Longitud máxima |
| `boolean` | Debe ser booleano | `email` | Formato de correo |

**Reglas de conjunto**

| Regla | Descripción |
| --- | --- |
| `unique` | Una columna no debe repetirse |
| `unique_combination` | Una combinación de columnas no debe repetirse |
| `row_count_min` | Mínimo de filas esperado (post-MVP) |
| `row_count_max` | Máximo de filas permitido (post-MVP) |

## Estado de implementación (v0.1.0-alpha.4)

Implementadas: `required_column`, `required`, `email`, `allowed_values`, `unique`, `unique_combination`, `date`, `min`, `max`, `min_length`, `max_length`, `regex`, `number`, `integer`, `decimal`, `boolean`.
Aún no implementadas (se omiten en silencio — ver abajo): `forbidden_column`, `min_columns`, `max_columns`, `string`, `row_count_min`, `row_count_max`.

Una regla de un tipo aún no implementado nunca interrumpe la ejecución: el motor simplemente no la evalúa, así que un archivo de reglas que ya declara por ejemplo `string` para un incremento futuro sigue funcionando hoy sin generar hallazgos para esa regla.

## Decisiones de comportamiento

Estas son decisiones de implementación para reglas donde el esquema en sí deja el comportamiento abierto. Pueden revisarse en incrementos posteriores; hasta entonces, este es el comportamiento documentado y probado. En cada regla de abajo, "vacío" significa vacío según `values.emptyValues`/`values.trim` (ver la nota de `emptyValues` más abajo) — combine una regla con una regla `required` en la misma columna si esa columna también debe ser obligatoria, para que un mismo valor faltante no genere dos hallazgos (uno de `required`, otro de la otra regla).

**`email`**
- Validación práctica de formato de correo, no RFC 5322 completo: exactamente un `@`, partes local y de dominio no vacías, el dominio contiene un punto, y el valor no tiene espacios en blanco.
- Comparación de cadenas simple a propósito, no una expresión regular, para descartar por completo el riesgo de backtracking catastrófico (ReDoS).
- Los valores vacíos se ignoran (sin hallazgo); use una regla `required` en la misma columna para hacerla obligatoria.

**`allowed_values`**
- El valor debe pertenecer al catálogo `values` de la regla.
- Comparación ordinal / sensible a mayúsculas (`"active"` **no** coincide con `"Active"`). Todavía no hay normalización cultural ni comparación insensible a mayúsculas, y actualmente no existe ningún setting para cambiar esto.
- Los valores vacíos se ignoran (sin hallazgo); use una regla `required` en la misma columna si es necesario.
- Una regla con catálogo `values` ausente o vacío es un **error de configuración de reglas** — un error técnico/de ejecución (exit code 2), no un hallazgo de datos — validado de forma anticipada, antes de leer cualquier fila.

**`unique`**
- La primera aparición de un valor siempre es válida.
- Cada repetición posterior de un valor **no vacío** genera un hallazgo.
- Los valores vacíos se ignoran (sin hallazgo); use una regla `required` en la misma columna si es necesario.
- Comparación ordinal / sensible a mayúsculas; respeta `values.trim`.

**`unique_combination`**
- Usa `rule.columns` (no `column`) para construir una clave compuesta a partir de varias columnas.
- La primera aparición de una combinación siempre es válida.
- Cada repetición posterior de una combinación **no vacía** genera un hallazgo. Una combinación es "vacía" (se ignora) solo cuando *todas* sus columnas están vacías en esa fila — una combinación con algunas columnas vacías y otras no sigue verificándose contra duplicados.
- Si `unique_combination` referencia una columna que no existe en el dataset, eso se reporta una vez como **hallazgo estructural** (el mismo tratamiento que `required_column` da a una columna faltante) — no como una excepción lanzada, porque es un problema de datos/autoría de reglas, no una falla de la herramienta.

**`date`**
- Un `format` explícito siempre gana, y se analiza con el parseo exacto de .NET (`yyyy-MM-dd`, etc.) contra la cultura invariante — un string de formato no es ambiguo sin importar la configuración regional.
- Sin `format`, el valor se analiza según `settings.culture` (así que `07/05/2026` significa una fecha distinta bajo `en-US` que bajo `es-NI`).
- Los valores vacíos se ignoran (sin hallazgo); use una regla `required` en la misma columna si es necesario.
- Un `settings.culture` inválido es un **error técnico/de ejecución** (exit code 2) — pero solo se valida cuando la regla realmente lo necesita, es decir, cuando no se da `format`.

**`min` / `max`**
- Comparación numérica contra `rule.min` / `rule.max` (inclusiva: `min` acepta valores iguales a él, `max` también). Se admiten decimales.
- Los números se analizan usando `settings.culture` vía `CulturalParsing`, siguiendo los separadores reales de `CultureInfo` de .NET para ese nombre de cultura (no asuma los separadores de una cultura por su nombre — verifique con .NET si tiene dudas).
- Un valor que no es un número válido para esa cultura produce un **hallazgo de datos** ("no es un número válido"), no un error técnico — el archivo está mal formado, no la regla.
- Los valores vacíos se ignoran (sin hallazgo); use una regla `required` en la misma columna si es necesario.
- Una regla sin `min` (o `max`) configurado, o un `settings.culture` inválido, es un **error técnico/de ejecución** (exit code 2), validado antes de leer cualquier fila.

**`number` / `decimal`**
- Mismo análisis numérico que `min`/`max` (vía `CulturalParsing`, sensible a `settings.culture`). `number` y `decimal` aceptan los mismos valores — enteros y decimales por igual (`"10"` es un `decimal` válido, ya que todo número entero es un decimal válido en términos de tipo numérico) — y existen como `ruleId` separados solo porque el esquema los declara por separado.
- El reporte siempre lleva el valor de celda original, sin modificar; ninguna de las dos reglas lo reescribe ni normaliza.
- Los valores vacíos se ignoran (sin hallazgo); use una regla `required` en la misma columna si es necesario.
- Un `settings.culture` inválido es un **error técnico/de ejecución** (exit code 2), validado antes de leer cualquier fila.

**`integer`**
- Se analiza como número entero según `settings.culture`; se aceptan separadores de miles, pero el separador decimal de la cultura **nunca se acepta, en absoluto** — incluyendo un `.0` final. `"10.0"` se rechaza como "no es un entero" aunque matemáticamente sea un número entero; use `decimal` o `number` si debe aceptarse una representación fraccionaria de un número entero. Esto mantiene la regla simple y predecible en lugar de intentar detectar "parte fraccionaria igual a cero".
- Los valores vacíos se ignoran (sin hallazgo); use una regla `required` en la misma columna si es necesario.
- Un `settings.culture` inválido es un **error técnico/de ejecución** (exit code 2), validado antes de leer cualquier fila.

**`boolean`**
- **No** es sensible a la cultura — el conjunto de valores aceptados es fijo, no depende de `settings.culture`, para mantener el comportamiento simple y predecible. La comparación no distingue mayúsculas.
- Aceptados como verdadero: `true`, `1`, `yes`, `y`, `si`, `sí`.
- Aceptados como falso: `false`, `0`, `no`, `n`.
- Cualquier otro valor genera un hallazgo.
- Los valores vacíos se ignoran (sin hallazgo); use una regla `required` en la misma columna si es necesario.

**`min_length` / `max_length`**
- Verificaciones de longitud de texto contra `rule.minLength` / `rule.maxLength`, medidas después de `values.trim` (misma normalización que en todos lados).
- Los valores vacíos se ignoran (sin hallazgo); use una regla `required` en la misma columna si es necesario.
- Una regla sin `minLength` (o `maxLength`) configurado es un **error técnico/de ejecución** (exit code 2), validado antes de leer cualquier fila.

**`regex`**
- Compara el valor contra `rule.pattern`.
- Cada coincidencia se ejecuta con un timeout acotado (250ms) para protegerse de backtracking catastrófico (ReDoS) proveniente de un patrón definido por el autor de las reglas.
- Los valores vacíos se ignoran (sin hallazgo); use una regla `required` en la misma columna si es necesario.
- Un `pattern` ausente/vacío, un patrón inválido, **o un timeout de coincidencia** son todos **errores técnicos/de ejecución** (exit code 2) — un patrón problemático es un problema de autoría de reglas, suficientemente riesgoso como para que degradarlo a un hallazgo de datos ocultaría el problema real. El patrón se compila y valida antes de leer cualquier fila.
- `email` sigue siendo deliberadamente libre de expresiones regulares (ver arriba); `regex` es para todo lo demás que necesite coincidencia de patrones.

**`emptyValues`**
- `values.emptyValues` se compara **sin distinguir mayúsculas**: `"NULL"`, `"null"` y `"Null"` se tratan como el mismo marcador de vacío, porque las exportaciones empresariales de CSV/Excel mezclan mayúsculas para el mismo significado. Esto aplica en todo lugar donde se verifica el vacío — `required`, y el comportamiento "ignorar vacío" de las demás reglas por celda descritas arriba.

**La configuración de reglas se valida antes de abrir el archivo de entrada**
- Una regla mal configurada (falta `min`/`max`/`minLength`/`maxLength`/`pattern`/`values`, un patrón `regex` inválido, o un `settings.culture` inválido necesario para `date`/`min`/`max`/`number`/`integer`/`decimal`) se detecta durante la validación del archivo de reglas, *antes* de que TabularAudit abra el CSV — así un archivo de reglas defectuoso nunca deja abierto un handle del archivo de entrada tras una salida por error técnico.

**Redacción (`--redact-values`)**
- Enmascara `finding.value` como `"***REDACTED***"` (solo cuando no es ya `null`).
- También evita que el valor original de la celda quede incluido en `finding.message` — cada regla construye un mensaje **neutral** cuando la redacción está activa, y su mensaje detallado normal en caso contrario:

  | Regla | Mensaje neutral |
  | --- | --- |
  | `required` | "Required value is missing." |
  | `email` | "Invalid email format." |
  | `allowed_values` | "Value is not in the allowed catalog." |
  | `unique` | "Duplicate value found." |
  | `unique_combination` (duplicado) | "Duplicate combination found." |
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

- El mensaje de `required_column`, y el mensaje estructural de "columna(s) faltante(s)" de `unique_combination`, no se ven afectados por la redacción — solo nombran una *columna*, nunca un valor de celda.
- `id`, `ruleId`, `severity`, `column` y `row` siempre se reportan completos, con o sin redacción — solo el valor de celda en sí se enmascara.
