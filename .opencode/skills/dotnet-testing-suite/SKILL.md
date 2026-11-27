---
name: .NET Testing Suite
description: Convenciones de pruebas unitarias, de integración y de arquitectura para ConcertTicketing (xUnit, NSubstitute, NetArchTest). Usar al crear o modificar tests en src/tests.
---

# Skill: Suite de Pruebas (.NET 11)

## Cuándo usarla
Al crear o ampliar proyectos de prueba en `src/tests/**`.

## Proyectos existentes
- `Domain.UnitTests` (118 tests): invariantes, transiciones, value objects, eventos.
- `Application.UnitTests` (49 tests): handlers con mocks, validators, ValidationBehavior, perfiles AutoMapper.
- Futuros: `Architecture.Tests` (NetArchTest) y `IntegrationTests` (WebApplicationFactory / Testcontainers).

## Convenciones
1. Nombre: `Método_Escenario_ResultadoEsperado` (ej. `Handle_WithExpiredHold_Should_ThrowDomainException`).
2. AAA: Arrange / Act / Assert separados por línea en blanco. Un concepto por test.
3. `[Theory]` + `[InlineData]` para rangos de entradas inválidas.
4. Aserciones con `Assert` de xUnit (el proyecto no usa FluentAssertions).
5. Carpeta de tests espejo del módulo: `Catalog/`, `Ticketing/`, `Ordering/`, `Identity/`, `Common/`, `Queries/`.

## Helpers (Application.UnitTests/TestHelpers.cs)
- `TestHelpers.NowUtc`: reloj fijo 2026-06-01 12:00 UTC. Todos los tests usan fechas relativas a este valor.
- `TestHelpers.CreateClock(now?)`: mock de `IDateTimeProvider`; pasar `now` para simular expiraciones.
- `TestHelpers.CreateMapper(): IMapper real con los 4 perfiles (no mockear AutoMapper).

## NSubstitute — trampas conocidas
- Configurar mocks de colecciones con `Arg.Any<IReadOnlyCollection<Guid>>()`: el dominio devuelve wrappers nuevos (`AsReadOnly()`) que no son referencia-iguales.
- Capturar entidades guardadas: `await repo.AddAsync(Arg.Do<T>(x => saved = x), Arg.Any<CancellationToken>())`.
- Verificar NO-efectos: `DidNotReceiveWithAnyArgs()` (p. ej. que un pago fallido no llame a SaveChanges).

## Qué cubrir siempre
- Camino feliz + cada invariante/transición inválida del agregado.
- Que los efectos secundarios NO ocurran cuando falla la validación de negocio.
- Concurrencia lógica: asiento re-bloqueado por otro hold no debe liberarse al expirar el hold viejo.
- Mapeo: `AssertConfigurationIsValid()` + tests de DTO con datos reales.

## Architecture.Tests (pendiente, reglas objetivo)
- Domain no referencia ningún otro proyecto ni paquete.
- Application no referencia Infrastructure/Api/UI.
- Interfaces de repositorio viven en `Application.Interfaces.*`.
- Entidades de Domain no tienen setters públicos.

## Ejecución
`dotnet test ConcertTicketing.sln` — reportar siempre el resumen pasados/fallidos y actualizar `memory.md`.
