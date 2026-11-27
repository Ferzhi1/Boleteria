# Project Memory (`memory.md`) — ConcertTicketing (.NET 11)

## 1. Regla Operativa Obligatoria
- **SIEMPRE PREGUNTAR ANTES DE AVANZAR O HACER CAMBIOS:** Ningún agente (primario o subagente) puede crear, modificar o eliminar archivos, ni pasar a una siguiente tarea/fase, sin antes explicar la propuesta al usuario y recibir confirmación explícita.

## 2. Resumen del Proyecto
- **Dominio:** Plataforma de Venta de Boletos de Conciertos (Alta concurrencia, bloqueo temporal de asientos y emisión de boletos digitales QR).
- **Framework:** .NET 11 (`net11.0`, SDK `11.0.100`).
- **Estilos y Patrones:** Clean Architecture, Domain-Driven Design (DDD Táctico y Estratégico), POO con Modelo de Dominio Rico y Principios SOLID.
- **Regla de Interfaces:** Todas las interfaces de repositorios, Unit of Work y servicios externos residen en `src/core/Application/Interfaces`.
- **Stack de Aplicación:**
  - **MediatR:** CQRS (`Command` / `Query`), `IPipelineBehavior` y despacho de `IDomainEvent`.
  - **FluentValidation:** Validadores desacoplados ejecutados automáticamente en `ValidationBehavior` y reutilizados en formularios Blazor.
  - **AutoMapper:** Perfiles de mapeo modulares entre Entidades/Proyecciones y DTOs/ViewModels.
- **Tiempo Real:** SignalR (`SeatHub`) para notificar bloqueos y compras de asientos en vivo.
- **Frontend:** Blazor Web App (.NET 11) en `src/UI`.
- **Testing:** xUnit, FluentAssertions, NSubstitute y NetArchTest en `src/tests`.

## 3. Estructura Real de la Solución (`ConcertTicketing.sln`)
| Capa / Carpeta | Ruta | Agente Responsable | Estado |
| :--- | :--- | :--- | :--- |
| **Domain** | `src/core/Domain` | `catalog-agent`, `ticketing-agent`, `ordering-agent`, `identity-agent` | **Completado (0 errores, 0 warnings)** |
| **Application (+ Interfaces)** | `src/core/Application` (`Interfaces/`) | Agentes por módulo | **Completado (0 errores, 0 warnings)** |
| **Infrastructure** | `src/infrastructure` | Agentes por módulo | **Completado (0 errores, 0 warnings)** |
| **Web API** | `src/Api` | `api-ui-agent` | **Completado (0 errores, 0 warnings)** |
| **Blazor UI** | `src/UI` (`UI` + `UI.Client`) | `api-ui-agent` | **Completado (0 errores, 0 warnings)** |
| **Tests** | `src/tests/Domain.UnitTests`, `Application.UnitTests`, `Infrastructure.UnitTests`, `Api.IntegrationTests`, `UI.UnitTests` | `test-agent` | **Completado (236 tests: 118 Domain + 49 Application + 13 Infrastructure + 19 Api + 37 UI, 100% aprobados)** |
| **Ecosistema OpenCode** | `AGENTS.md`, `opencode.jsonc`, `.opencode/agents`, `.opencode/skills` | Arquitecto | **Completado (6 agentes + 5 skills)** |

## 4. Detalle de la Capa `Domain` Implementada (`src/core/Domain`)
- **`Common/`**: `Entity<TId>`, `AggregateRoot<TId>`, `ValueObject`, `IDomainEvent`, `DomainEventBase`, `DomainException`.
- **`ValueObjects/`**: `Money`, `Email`, `SeatCoordinate`, `VenueAddress`.
- **`Catalog/`**:
  - Aggregate Roots: `Concert`, `Venue`.
  - Entities: `TicketTier`, `VenueSection`.
  - Enums & Events: `ConcertStatus`, `ConcertCreatedDomainEvent`, `ConcertPublishedDomainEvent`, `ConcertCancelledDomainEvent`.
- **`Ticketing/`**:
  - Aggregate Roots: `ConcertSeat` (con `Version` para concurrencia optimista), `SeatHold` (bloqueo temporal con TTL y máximo 8 asientos), `Ticket` (emisión con QR y Check-In).
  - Enums & Events: `SeatStatus`, `SeatHoldStatus`, `TicketStatus`, `SeatsHeldDomainEvent`, `SeatHoldConfirmedDomainEvent`, `SeatHoldExpiredDomainEvent`, `TicketIssuedDomainEvent`, `TicketCheckedInDomainEvent`.
- **`Ordering/`**:
  - Aggregate Roots & Entities: `Order`, `OrderItem`.
  - Enums & Events: `OrderStatus`, `OrderCreatedDomainEvent`, `OrderPaidDomainEvent`, `OrderCancelledDomainEvent`.
- **`Identity/`**:
  - Aggregate Root: `Customer`.
  - Events: `CustomerRegisteredDomainEvent`.

## 5. Historial de Cambios Aprobados
- **[2026-11-27] Inicialización de Plan y Memoria:** Creación de `PLAN.md` y `memory.md`.
- **[2026-11-27] Estructura de Carpetas y Proyectos .NET 11:** Creación de `src/core/Domain`, `src/core/Application/Interfaces`, `src/infrastructure`, `src/Api`, `src/UI`, `src/tests` y solución `ConcertTicketing.sln`.
- **[2026-11-27] Implementación de Capa `Domain`:** Creación completa de primitivas DDD, Value Objects y módulos `Catalog`, `Ticketing`, `Ordering` e `Identity` en `src/core/Domain`.
- **[2026-11-27] Tests de Capa `Domain`:** Creación de `src/tests/Domain.UnitTests` (xUnit, net11.0) con 118 pruebas unitarias cubriendo Common, ValueObjects, Catalog, Ticketing, Ordering e Identity. Resultado: 118/118 aprobadas.
- **[2026-11-27] Implementación de Capa `Application`:** Paquetes MediatR 15.0.0, FluentValidation.DependencyInjectionExtensions 12.2.0 y AutoMapper 17.0.0 (se descartó AutoMapper.Extensions.Microsoft.DependencyInjection 12.0.1 por vulnerabilidades NU1903; la integración DI viene incluida en AutoMapper moderno). Creados: `Common/` (ICommand/IQuery, ValidationBehavior, LoggingBehavior, ApplicationValidationException, NotFoundException, DomainEventNotification<T>), todas las interfaces en `Interfaces/` (IUnitOfWork, IDateTimeProvider, repositorios por módulo, IPaymentGateway, IQrCodeGenerator), casos de uso CQRS con validators y DTOs para Catalog, Ticketing, Ordering e Identity, perfiles AutoMapper por módulo y `DependencyInjection.AddApplication()`.

- **[2026-11-27] Tests de Capa `Application`:** Creación de `src/tests/Application.UnitTests` (xUnit + NSubstitute, net11.0) con 49 pruebas: ValidationBehavior, validación de perfiles AutoMapper (`AssertConfigurationIsValid`), handlers de comandos (CreateConcert, PublishConcert, HoldSeats, ReleaseExpiredHolds, CreateOrderFromHold, PayOrder, RegisterCustomer), validators FluentValidation y handlers de queries con mapeo real de DTOs. Resultado acumulado: 167/167 aprobadas (118 Domain + 49 Application).
- **[2026-11-27] Ecosistema OpenCode (Agentes y Skills):** Creados `AGENTS.md` (Regla de Oro + reglas de dependencia), `opencode.jsonc` (instructions: AGENTS.md/memory.md; edit/shell en `ask`, build/test en `allow`), 6 agentes en `.opencode/agents/` (`catalog-agent`, `ticketing-agent`, `ordering-agent`, `identity-agent`, `blazor-agent`, `test-agent`; cada uno con permisos de edición limitados a su módulo y regla de preguntar siempre) y 5 skills en `.opencode/skills/` (`clean-ddd-dotnet`, `cqrs-mediatr-stack`, `blazor-ticket-ui`, `dotnet-testing-suite`, `memory-sync`). Skills registradas y visibles por OpenCode.
- **[2026-11-27] Implementación de Capa `Infrastructure`:** Paquetes `Microsoft.EntityFrameworkCore.Sqlite` 11.0.0 (proveedor de desarrollo; conexión por parámetro para cambiar a SQL Server después) y `Microsoft.EntityFrameworkCore.Design` 11.0.0 (PrivateAssets, para migraciones futuras). Eliminado `Class1.cs`. Creados: `Persistence/ConcertTicketingDbContext` (7 DbSets por agregado), 10 configuraciones `IEntityTypeConfiguration` (owned types para VOs, backing fields `_ticketTiers`/`_sections`/`_items` con `PropertyAccessMode.Field`, `SeatHold._seatIds` como colección primitiva JSON, enums como string, `ConcertSeat.Version` con `IsConcurrencyToken()`, índices únicos Email/SerialNumber y Status+ExpiresAtUtc), 7 repositorios + helper `UpdateIfDetached`, `UnitOfWork` (captura eventos antes de guardar → SaveChanges → publica `DomainEventNotification<T>` vía reflexión + `IPublisher` → ClearDomainEvents), `DatabaseInitializer` (EnsureCreated, pendiente migraciones), `Services/` (SystemDateTimeProvider, DevPaymentGateway stub `PAY-{guid:N}`, QrCodeGenerator HMACSHA256 determinista) y `DependencyInjection.AddInfrastructure(connectionString, qrSigningKey?)`. Nuevo proyecto `src/tests/Infrastructure.UnitTests` (Sqlite in-memory real, agregado a la solución) con 13 pruebas de humo: round-trip de agregados/VOs/colecciones, consultas de repositorio, despacho de eventos, concurrencia optimista, unicidad de email y firma QR. Build: 0 errores, 0 warnings. Tests: 180/180 aprobados (118 Domain + 49 Application + 13 Infrastructure).
- **[2026-11-27] Brechas E2E en `Application`/`Infrastructure` + Capas `Web API`, `Blazor UI` y sus Pruebas:** Completadas en `Application` las queries `GetConcertByIdQuery` y `GetConcertSeatsQuery`, además de `OrderPaidDomainEventHandler` (confirma `SeatHold`, marca asientos `Sold`, descuenta cupo en `TicketTier` y emite boletos con `IQrCodeGenerator`), ajustando `UnitOfWork` para limpiar eventos antes de publicar notificaciones y clonando Value Objects owned (`Money`/`SeatCoordinate`) al crear `OrderItem`, `Ticket` y `ConcertSeat`. Implementada `src/Api` (`ApiExceptionHandler` con `ProblemDetails` 400/404/409, endpoints `CatalogEndpoints`/`TicketingEndpoints`/`OrderingEndpoints`/`IdentityEndpoints`, `SeatHub` en `/hubs/seats` con grupos `concert-{id}` y handlers `SeatHeld`/`SeatReleased`/`SeatSold`, `ExpiredHoldCleanupService` y `DevelopmentDataSeeder`). Implementada `src/UI` (`UI` + `UI.Client` `InteractiveAuto` sin referencias a `Infrastructure` ni `EF Core`: `BookingStateContainer` scoped, `ConcertTicketingApiClient` + `ApiException`, `SeatHubClient` con `WithAutomaticReconnect()`, validadores `FluentValidation` locales, `ConcertCatalog`, `ConcertDetail` + `InteractiveSeatMap`, `SeatHoldTimer`, `Checkout`, `MyTicketsWallet` y `CustomerRegister`). Creados y agregados a `ConcertTicketing.sln` los proyectos `src/tests/Api.IntegrationTests` (19 tests con `WebApplicationFactory` + SQLite in-memory + `SeatHub`) y `src/tests/UI.UnitTests` (37 tests con `bUnit` + `NSubstitute`). Verificación final: `dotnet build ConcertTicketing.sln --no-restore` (0 errores, 0 warnings) y `dotnet test ConcertTicketing.sln --no-build` (236/236 aprobados: 118 Domain + 49 Application + 13 Infrastructure + 19 Api + 37 UI).
- **[2026-11-27] Configuración de `.gitignore`, `.dockerignore` y Docker (Build pendiente de daemon):** Creados `.gitignore`, `.dockerignore`, `src/Api/Dockerfile`, `src/UI/Dockerfile` (multi-stage `net11.0`, puerto `8080`) y `docker-compose.yml` (servicios `api` en `5264:8080` y `ui` en `5273:8080`). `docker compose build` falló al intentar conectar con `npipe:////./pipe/dockerDesktopLinuxEngine` porque Docker Desktop no estaba iniciado; pendiente ejecutar `docker compose build` con Docker Desktop activo.
- **[2026-11-27] Build Docker verificado:** Con Docker Desktop activo, `docker compose build` compiló y publicó con éxito las imágenes `concertticketing-api:latest` (`src/Api/Dockerfile`) y `concertticketing-ui:latest` (`src/UI/Dockerfile`) sobre `mcr.microsoft.com/dotnet/sdk:11.0` y `mcr.microsoft.com/dotnet/aspnet:11.0`.
- **[2026-11-27] Nota de Infraestructura (BD en Azure pendiente):** El usuario indicó que se utilizará una base de datos en **Azure** (aún no implementada). `Infrastructure` y `docker-compose.yml` mantienen SQLite temporalmente mediante `ConnectionStrings:DefaultConnection` parametrizable para migrar sin cambios de dominio/aplicación.
- **[2026-11-27] Inicialización Git y Push a GitHub:** Inicializada rama `main` (278 archivos en commit inicial `caa90cd` respetando `.gitignore`) y subida al remoto `https://github.com/Ferzhi1/Boleteria.git`.

## 6. Detalle de la Capa `Application` (`src/core/Application`)
- **Interfaces (regla del usuario: todas las interfaces aquí):** `Interfaces/IUnitOfWork.cs`, `Interfaces/IDateTimeProvider.cs`, `Interfaces/Catalog/`, `Interfaces/Ticketing/`, `Interfaces/Ordering/`, `Interfaces/Identity/`, `Interfaces/Services/IPaymentGateway.cs`, `IQrCodeGenerator.cs`.
- **Casos de uso:** CreateConcert, PublishConcert, GetUpcomingConcerts, GetConcertById (Catalog); HoldSeats, ReleaseExpiredHolds, GetConcertSeats, GetCustomerTickets (Ticketing); CreateOrderFromHold, PayOrder, GetOrderDetails, `OrderPaidDomainEventHandler` (Ordering); RegisterCustomer, GetCustomerProfile (Identity).
- **Pipeline MediatR:** LoggingBehavior → ValidationBehavior (FluentValidation) → Handler.
- **Eventos de dominio:** `DomainEventNotification<TDomainEvent>` envuelve `IDomainEvent` como `INotification` para que Infrastructure los despache sin acoplar Domain a MediatR.

## 7. Detalle de `Web API` (`src/Api`) y `Blazor UI` (`src/UI`)
- **API (`src/Api`):** Minimal APIs por módulo (`/api/concerts`, `/api/holds`, `/api/orders`, `/api/customers`, `/api/customers/{id}/tickets`), `ApiExceptionHandler` (RFC 9457 `ProblemDetails`), `SeatHub` en `/hubs/seats` (`JoinConcertGroup`, `LeaveConcertGroup`; notificaciones `SeatHeld`, `SeatReleased`, `SeatSold`), `ExpiredHoldCleanupService` y `DevelopmentDataSeeder`.
- **UI (`src/UI` + `src/UI.Client`):** `AddConcertTicketingClientServices(apiBaseUrl)` compartido entre Server y WASM (`InteractiveAuto`), `BookingStateContainer` (scoped, máx. 8 asientos), `ConcertTicketingApiClient` con parser `ProblemDetails`, `SeatHubClient` con reconexión automática y re-sincronización, y páginas `ConcertCatalog`, `ConcertDetail` + `InteractiveSeatMap`, `SeatHoldTimer`, `Checkout`, `MyTicketsWallet` y `CustomerRegister`.
- **ADRs clave:**
  - **ADR-01 (Value Objects Owned en EF Core):** Al copiar `Money` o `SeatCoordinate` desde una entidad rastreada (`TicketTier` o `ConcertSeat`) hacia otra entidad nueva (`ConcertSeat`, `OrderItem`, `Ticket`), crear siempre una nueva instancia (`Money.Create(...)` / `SeatCoordinate.Create(...)`) para evitar conflictos de propietario único en el `ChangeTracker` de EF Core.
  - **ADR-02 (Despacho reentrante de eventos en `UnitOfWork`):** Limpiar `DomainEvents` de los agregados tras `SaveChangesAsync` y antes de `IPublisher.Publish` evita re-despachos duplicados cuando un handler de dominio persiste cambios secundarios en el mismo scope.
