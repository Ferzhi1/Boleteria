---
name: Clean DDD .NET
description: Reglas tácticas de DDD, POO y SOLID para escribir Domain en ConcertTicketing (.NET 11). Usar al crear o modificar entidades, aggregate roots, value objects o domain events.
---

# Skill: Clean Architecture + DDD + POO + SOLID (.NET 11)

## Cuándo usarla
Al crear o modificar código en `src/core/Domain/**` o al revisar que Application/Infrastructure respeten las reglas de dependencia.

## Reglas de dependencia (Clean Architecture)
```text
Domain ← Application ← Infrastructure / Api / UI
```
- Domain: CERO paquetes NuGet y CERO referencias a otros proyectos.
- Application: solo referencia Domain + MediatR/FluentValidation/AutoMapper.
- Interfaces de repositorios y servicios: SIEMPRE en `src/core/Application/Interfaces/`.
- Infrastructure implementa interfaces; nadie referencia Infrastructure salvo los hosts (Api).

## Plantillas DDD

### Entity (ya existe en Domain/Common/Entity.cs)
- Hereda `Entity<TId>`; constructor privado sin parámetros para EF Core + constructor privado con datos.
- Factory method estático `Create(...)` que valida invariantes y lanza `DomainException(mensaje, codigo_snake_case)`.
- Propiedades con `private set`/`private init`. NUNCA `public set`.

### Aggregate Root
- Hereda `AggregateRoot<TId>`; muta estado solo mediante métodos de negocio expresivos (`Publish()`, `Hold(holdId)`, `MarkAsPaid(...)`).
- Colecciones: `private readonly List<T> _items = []` + `public IReadOnlyCollection<T> Items => _items.AsReadOnly();`.
- Eventos: `RaiseDomainEvent(new XxxDomainEvent(...))` dentro del método que causa el cambio.
- Las transiciones de estado inválidas lanzan `DomainException`; las idempotentes retornan sin efecto (ver `Order.Cancel`).

### Value Object
- Hereda `ValueObject` (Domain/Common); inmutable, igualdad por componentes (`GetEqualityComponents`).
- Factory `Create(...)` con validación y normalización (mayúsculas/minúsculas, trim).
- Existentes: `Money`, `Email`, `SeatCoordinate`, `VenueAddress`. Reutilízalos; no crees duplicados.

### Domain Event
- `sealed record XxxDomainEvent(...) : DomainEventBase;` en `<Módulo>/Events/`.
- Solo datos primitivos/Guids/Value Objects; sin lógica ni referencias a entidades.
- Se despachan desde el UnitOfWork de Infrastructure envueltos en `DomainEventNotification<T>`.

## SOLID en este proyecto
- **S**: un handler por caso de uso; un validator por command; entidades sin responsabilidades de persistencia.
- **O**: nuevos comportamientos transversales = nuevo `IPipelineBehavior`; nuevas reglas de precio = Strategy, no modificar handlers existentes.
- **L**: no romper contratos de `Entity<TId>`/`ValueObject` (igualdad, GetHashCode).
- **I**: interfaces pequeñas y segregadas por agregado (ver Interfaces/).
- **D**: los handlers dependen de interfaces, nunca de clases de Infrastructure.

## Prohibido
- Entidades anémicas (lógica en handlers/servicios en vez del agregado).
- Exponer `IQueryable<T>` fuera de Infrastructure.
- Que un agregado referencie otro agregado por objeto (solo por `Guid` Id).
- Lógica de negocio en Infrastructure o en la UI.
