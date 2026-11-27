---
name: Blazor Ticket UI
description: Patrones de componentes Blazor, SignalR en tiempo real, estado de compra y formularios FluentValidation para la venta de boletos. Usar al trabajar en src/UI o src/Api.
---

# Skill: Blazor UI + API para Venta de Boletos

## Cuándo usarla
Al crear páginas, componentes o endpoints en `src/UI/**` o `src/Api/**`.

## Páginas previstas
| Página | Función |
| :--- | :--- |
| `ConcertCatalog` | Cartelera con filtros (ciudad, fecha, artista) → `GetUpcomingConcertsQuery` |
| `ConcertDetail` + `InteractiveSeatMap` | Mapa de asientos por sección; selección múltiple (máx. 8) → `HoldSeatsCommand` |
| `SeatHoldTimer` | Componente flotante con cuenta regresiva del hold (10 min); al expirar, limpia selección |
| `Checkout` | Resumen + pago → `CreateOrderFromHoldCommand` + `PayOrderCommand` |
| `MyTicketsWallet` | Boletos del cliente con QR → `GetCustomerTicketsQuery` |

## Reglas de componentes
1. Componentes pequeños con `[Parameter]` tipados; sin lógica de negocio en Razor.
2. Estado de compra (hold activo, asientos seleccionados, expiración) en `BookingStateContainer` registrado **scoped**; notificar cambios con evento `OnChange`. Prohibido estado estático compartido.
3. Render mode: páginas interactivas con `@rendermode InteractiveAuto`; componentes que usen SignalR deben funcionar en Server y WASM.
4. Llamadas a API con cliente HTTP tipado registrado en DI; manejar `ProblemDetails` (400 validación → mostrar errores por campo; 404 → mensaje amigable).
5. Formularios: `EditForm` + validación FluentValidation (reutilizar reglas de Application cuando el proyecto UI.Client pueda referenciar Application; si no, espejar reglas en un validator local).

## SignalR (`SeatHub` en src/Api)
- Grupos por concierto: `concert-{id}`. Eventos: `SeatHeld`, `SeatReleased`, `SeatSold`.
- El cliente se une al grupo al abrir el mapa y se sale al navegar (`IAsyncDisposable`).
- `HubConnection` con `WithAutomaticReconnect`; re-sincronizar el mapa completo tras reconectar.
- El hub se alimenta de los domain events (`SeatsHeldDomainEvent`, etc.) vía notification handlers en Api.

## API (minimal API)
- Un archivo de endpoints por módulo: `MapCatalogEndpoints`, `MapTicketingEndpoints`, etc.
- Handlers delgados: recibir request → `ISender.Send(command/query)` → `Results.Ok/...`.
- Middleware/excepciones: `ApplicationValidationException` → 400 ProblemDetails con `errors`; `NotFoundException` → 404; `DomainException` → 409 con `code`.
