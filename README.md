# LoginIntelligent

Repositorio para una solucion **NuGet-first** orientada a diagnostico inteligente de logs en .NET, con un visor local en Angular para inspeccionar exportaciones diagnosticas sin depender de un backend.

## Overview

El repositorio combina dos piezas:

- **Librerias .NET** para capturar, normalizar y enriquecer eventos de log.
- **Angular Diagnostics Viewer** para abrir ficheros locales y revisar diagnosticos enriquecidos y contexto saneado.

## Design principles

- Arquitectura orientada a librerias reutilizables.
- Flujo de logging **fail-open**: el diagnostico no debe bloquear la aplicacion.
- Contrato canonico compartido entre integraciones y visor.
- Saneado de datos antes de salir del proceso o mostrarse.

## Main components

### .NET packages

- `src\LogIntelligence.Core`  
  Contratos canonicos, analisis, saneado y primitives del pipeline.

- `src\LogIntelligence.Extensions.Logging`  
  Integracion con `Microsoft.Extensions.Logging`.

- `src\LogIntelligence.Serilog`  
  Integracion con Serilog.

### Tests

- `tests\LogIntelligence.Core.Tests`
- `tests\LogIntelligence.Extensions.Logging.Tests`
- `tests\LogIntelligence.Serilog.Tests`

### Frontend

- `apps\diagnostics-viewer`  
  Aplicacion Angular 20 standalone para cargar ficheros diagnosticos locales.

## Tech stack

- **.NET**: multi-target `net8.0` y `net10.0`
- **C#**: nullable enabled, implicit usings, `LangVersion=preview`
- **Tests**: xUnit
- **Frontend**: Angular 20, Angular Material, Tailwind v3, RxJS 7

## Getting started

### Build .NET solution

```powershell
dotnet build .\BbaTools.sln
```

### Run .NET tests

```powershell
dotnet test .\BbaTools.sln
```

### Run Angular viewer

```powershell
Set-Location .\apps\diagnostics-viewer
npm install
npm start
```

Luego abre `http://127.0.0.1:4200/`.

### Run Angular tests

```powershell
Set-Location .\apps\diagnostics-viewer
npm test -- --watch=false --browsers=ChromeHeadless
```

## Repository structure

```text
src/    -> paquetes .NET
tests/  -> tests xUnit
apps/   -> aplicaciones companion, incluido el visor Angular
docs/   -> ADRs, backlog, governance y artefactos de arquitectura
```

## References

- `docs\architecture\adr\0001-initial-log-intelligence-boundaries.md`
- `docs\backlog\History1.1\README.md`
- `docs\governance\project-structure-rules.md`

