# Arquitectura

TabularAudit adopta una arquitectura por capas / Clean Architecture con la dependencia apuntando hacia el dominio. La CLI actúa como **composition root**: no contiene lógica de negocio, solo registra implementaciones y ejecuta el caso de uso.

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

## Regla de dependencias

- **Domain** no depende de nadie.
- **Application** depende de `Domain` y define las abstracciones (`IFileReader`, `IRuleLoader`, `IReportWriter`, `IRuleEngine`).
- **Infrastructure** depende de `Application` y `Domain` para implementar esas abstracciones.
- **Cli** depende de `Application` e `Infrastructure` para componer y ejecutar:

```csharp
services.AddApplication();      // casos de uso + abstracciones
services.AddInfrastructure();   // implementaciones: CSV, Excel, JSON, FileSystem
```

## Módulos conceptuales

- **CLI Layer** — recibe `tabular-audit validate <file> --rules <rules-file>`, valida argumentos, registra dependencias (composition root), invoca el caso de uso y presenta el resultado. Sin lógica de negocio.
- **Application Layer** — `ValidateTabularFileUseCase` coordina: leer archivo, cargar reglas, ejecutar validaciones, generar reporte y devolver resultado. Define las abstracciones que la infraestructura implementa.
- **Domain Layer** — conceptos: `AuditRule`, `AuditFinding`, `AuditReport`, `Severity`, `ColumnDefinition`, `TabularRow`, `ValidationResult`, `AuditSettings`. Sin dependencias externas.
- **Infrastructure Layer** — detalles técnicos: leer CSV/Excel, cargar reglas JSON, escribir reportes, acceder al sistema de archivos.

## Motor de reglas (extensibilidad)

Cada regla implementa `IValidationRule` y se registra con un patrón **Strategy + Factory**. Agregar una regla implica: (1) crear la clase, (2) registrarla por su `ruleId`, (3) añadir sus pruebas — sin tocar el núcleo del motor ni la CLI.

Ver la [Especificación de Producto y Técnica v0.1](../../TabularAudit-Spec-v0.1.md) completa para la línea base normativa.
