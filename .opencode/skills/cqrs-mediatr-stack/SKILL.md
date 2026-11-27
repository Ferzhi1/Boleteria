---
name: CQRS MediatR Stack
description: Estándar para crear casos de uso CQRS con MediatR, FluentValidation y AutoMapper en Application. Usar al agregar commands, queries, validators, DTOs o perfiles de mapeo.
---

# Skill: CQRS con MediatR + FluentValidation + AutoMapper

## Cuándo usarla
Al crear o modificar casos de uso en `src/core/Application/<Módulo>/`.

## Estructura por caso de uso
```text
Application/<Módulo>/
├── Commands/<NombreCasoDeUso>/
│   ├── <Nombre>Command.cs            # record : ICommand<TResponse>
│   ├── <Nombre>CommandValidator.cs   # AbstractValidator<TCommand>
│   └── <Nombre>CommandHandler.cs     # IRequestHandler<TCommand, TResponse>
├── Queries/<NombreCasoDeUso>/        # record : IQuery<TResponse> + handler
├── DTOs/                             # records inmutables
└── Mappings/<Módulo>MappingProfile.cs
```
Casos pequeños (validator + handler cortos) pueden ir en un solo archivo, como `PublishConcertCommand.cs`.

## Reglas del Command/Query
1. `sealed record` que implementa `ICommand<TResponse>` / `IQuery<TResponse>` (Application/Common/Messaging). Sin respuesta: `ICommand` (Unit).
2. El handler SOLO orquesta: cargar agregados por interfaz → llamar métodos de dominio → persistir vía `IUnitOfWork.SaveChangesAsync`. La lógica de negocio vive en el dominio.
3. Entidad inexistente: `throw new NotFoundException(nameof(Entity), id)`.
4. Tiempo: siempre `IDateTimeProvider.UtcNow`, nunca `DateTime.UtcNow` directo (testeabilidad).
5. Validación de FORMA (campos requeridos, longitudes, rangos) en FluentValidation; validación de NEGOCIO (transiciones, unicidad, cupo) en el dominio o handler.
6. El `ValidationBehavior` ejecuta los validators automáticamente; NO llames validators manualmente desde handlers.

## AutoMapper
- Un `Profile` por módulo. DTOs son records posicionales: mapear con `.ForCtorParam("Nombre", opt => opt.MapFrom(...))`.
- Value Objects se aplanan: `Money` → `(decimal Amount, string Currency)`; `SeatCoordinate` → `string` con `.ToString()`.
- Todo perfil nuevo debe pasar `AssertConfigurationIsValid()` (hay test en Application.UnitTests/Common/MappingProfileTests.cs).

## Registro DI
Todo se registra solo con `services.AddApplication()` (Application/DependencyInjection.cs): MediatR + LoggingBehavior + ValidationBehavior + validators + AutoMapper del assembly. No registrar handlers manualmente.

## Eventos de dominio entre módulos
- Un módulo reacciona a eventos de otro con `INotificationHandler<DomainEventNotification<TEvent>>`.
- Ejemplo previsto: Ticketing escucha `OrderPaidDomainEvent` para confirmar asientos y emitir boletos.
- NUNCA referenciar handlers de otro módulo directamente.
