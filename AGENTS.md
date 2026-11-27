# Instrucciones Globales del Proyecto — ConcertTicketing (.NET 11)

## Regla de Oro (obligatoria para todos los agentes)
**SIEMPRE PREGUNTAR ANTES DE AVANZAR O HACER CAMBIOS.**
1. Antes de crear, modificar o eliminar cualquier archivo, explica brevemente qué harás y por qué.
2. Usa la herramienta `question` para pedir confirmación explícita del usuario y espera su respuesta.
3. No avances a la siguiente fase o tarea sin aprobación.
4. Tras cada cambio aprobado y completado, actualiza `memory.md` (usa la skill `memory-sync`).

## Contexto del Proyecto
- App de venta de boletos de conciertos: **.NET 11**, Clean Architecture, DDD, POO (modelo de dominio rico), SOLID.
- Stack: MediatR (CQRS), FluentValidation (ValidationBehavior), AutoMapper (perfiles por módulo), SignalR (asientos en tiempo real), Blazor Web App.
- Lee `memory.md` al inicio de cada tarea para conocer el estado y las decisiones (ADRs).
- Plan maestro en `PLAN.md`.

## Estructura y Reglas de Dependencia
```text
src/core/Domain          → Sin dependencias externas. Entidades ricas, Aggregate Roots, Value Objects, Domain Events.
src/core/Application     → Depende solo de Domain. CQRS + validators + DTOs + perfiles AutoMapper.
src/core/Application/Interfaces → TODAS las interfaces (repositorios, IUnitOfWork, IDateTimeProvider, IPaymentGateway, IQrCodeGenerator) viven AQUÍ.
src/infrastructure       → Implementa las interfaces de Application. EF Core 11, servicios externos.
src/Api                  → Endpoints REST + SignalR Hub. Referencia Application e Infrastructure.
src/UI                   → Blazor Web App (UI + UI.Client).
src/tests                → Domain.UnitTests, Application.UnitTests (xUnit + NSubstitute).
```
- Prohibido: interfaces de repositorio/servicios en Domain o Infrastructure; lógica de negocio en handlers que deba estar en el dominio; entidades anémicas; `public set` en propiedades de dominio.
- Domain Events se despachan vía `DomainEventNotification<T>` (Application/Common/Events) desde el UnitOfWork de Infrastructure.

## Convenciones
- Namespaces raíz: `Domain.*`, `Application.*` (sin prefijo de carpeta).
- Un caso de uso por carpeta: `Commands/<Nombre>/` con Command + Validator + Handler.
- Tests: patrón `Método_Escenario_ResultadoEsperado`, xUnit + NSubstitute, `TestHelpers.CreateClock()` / `CreateMapper()`.
- Carga la skill correspondiente antes de trabajar (`clean-ddd-dotnet`, `cqrs-mediatr-stack`, `blazor-ticket-ui`, `dotnet-testing-suite`).
