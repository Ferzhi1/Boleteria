# Plan de Arquitectura: Sistema de Venta de Boletos de Conciertos (.NET 11)

> **Regla de Oro del Proyecto:** Siempre preguntar y obtener confirmación explícita del usuario antes de avanzar de fase o realizar cualquier cambio en archivos o código.

---

## 1. Estructura de la Solución (`ConcertTicketing.sln`)

```text
ConcertTicketing/
├── PLAN.md
├── memory.md
├── ConcertTicketing.sln
├── .opencode/
│   ├── agents/                             # 1 Agente por módulo + Blazor + Tests
│   └── skills/                             # Skills de arquitectura, CQRS, Blazor, Tests y Memoria
└── src/
    ├── core/
    │   ├── Domain/                         # [COMPLETADO] Entidades ricas POO, Aggregate Roots, Value Objects, Domain Events
    │   │   ├── Common/
    │   │   ├── ValueObjects/
    │   │   ├── Catalog/
    │   │   ├── Ticketing/
    │   │   ├── Ordering/
    │   │   └── Identity/
    │   └── Application/                    # [PENDIENTE] Casos de uso CQRS (MediatR, FluentValidation, AutoMapper)
    │       ├── Interfaces/                 # Contratos de Repositorios, UnitOfWork y Servicios Externos
    │       ├── Common/                     # Behaviors (Validation, Logging), Result, Exceptions
    │       ├── Catalog/
    │       ├── Ticketing/
    │       ├── Ordering/
    │       └── Identity/
    ├── infrastructure/                     # [PENDIENTE] EF Core 11, Repositorios, Pasarela de Pago, Generador QR
    ├── Api/                                # [PENDIENTE] Endpoints REST + SignalR Hub para asientos en tiempo real
    ├── UI/                                 # [BASE CREADA] Blazor Web App (.NET 11 InteractiveAuto)
    │   ├── UI/
    │   └── UI.Client/
    └── tests/                              # [PENDIENTE] UnitTests, IntegrationTests y ArchitectureTests
```

---

## 2. Roadmap y Estado de Fases

1. **[COMPLETADO] Fase 1 — Estructura y Solución .NET 11:** Carpetas `src/core/Domain`, `src/core/Application/Interfaces`, `src/infrastructure`, `src/Api`, `src/UI`, `src/tests` y `ConcertTicketing.sln`.
2. **[COMPLETADO] Fase 2 — Capa `Domain` (`src/core/Domain`):**
   - Primitivas DDD (`Entity<TId>`, `AggregateRoot<TId>`, `ValueObject`, `IDomainEvent`, `DomainException`).
   - Value Objects (`Money`, `Email`, `SeatCoordinate`, `VenueAddress`).
   - Módulos `Catalog`, `Ticketing`, `Ordering` e `Identity` con POO y encapsulamiento estricto.
3. **[COMPLETADO] Fase 3 — Capa `Application` (`src/core/Application`):**
   - Instalados **MediatR 15**, **FluentValidation 12** y **AutoMapper 17**.
   - Todas las interfaces en `src/core/Application/Interfaces` (`IConcertRepository`, `IVenueRepository`, `ISeatRepository`, `ISeatHoldRepository`, `ITicketRepository`, `IOrderRepository`, `ICustomerRepository`, `IUnitOfWork`, `IPaymentGateway`, `IQrCodeGenerator`, `IDateTimeProvider`).
   - Pipeline `LoggingBehavior` + `ValidationBehavior`, Commands, Queries, Validators, DTOs y MappingProfiles por módulo; `AddApplication()` en `DependencyInjection.cs`.
4. **[COMPLETADO] Fase 4 — Agentes y Skills de OpenCode (`.opencode/`):**
   - Creados `AGENTS.md`, `opencode.jsonc`, las 5 skills (`clean-ddd-dotnet`, `cqrs-mediatr-stack`, `blazor-ticket-ui`, `dotnet-testing-suite`, `memory-sync`) y los 6 agentes (`catalog-agent`, `ticketing-agent`, `ordering-agent`, `identity-agent`, `blazor-agent`, `test-agent`).
5. **[PENDIENTE] Fase 5 — Capa `Infrastructure` (`src/infrastructure`):**
   - Implementar persistencia con EF Core 11, repositorios, `UnitOfWork` y servicios de infraestructura.
6. **[PENDIENTE] Fase 6 — Capa `Api` y Frontend Blazor (`src/Api` y `src/UI`):**
   - Exponer endpoints por módulo, Hub de SignalR para asientos en vivo y vistas Blazor.
7. **[PENDIENTE] Fase 7 — Suite de Tests (`src/tests`):**
   - Crear proyectos de pruebas unitarias y de arquitectura con `test-agent`.
