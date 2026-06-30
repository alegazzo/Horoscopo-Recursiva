# ADR 0005 — Custom IDispatcher (Mediator Pattern)

**Status**: Accepted  
**Date**: 2026-06-29

## Context

The application uses CQRS with Commands and Queries dispatched through a central point. MediatR is the standard library for this in .NET, but it changed to a commercial license in 2025 (see ADR 0004).

## Decision

Implement a minimal custom mediator (~50 lines) instead of using MediatR.

## Implementation

```csharp
// Application/Dispatcher/IRequest.cs
public interface IRequest<TResponse> { }

// Application/Dispatcher/IHandler.cs
public interface IHandler<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, CancellationToken ct = default);
}

// Application/Dispatcher/IDispatcher.cs
public interface IDispatcher
{
    Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken ct = default);
}

// Application/Dispatcher/ServiceLocatorDispatcher.cs
public sealed class ServiceLocatorDispatcher : IDispatcher
{
    private readonly IServiceProvider _sp;
    public ServiceLocatorDispatcher(IServiceProvider sp) => _sp = sp;

    public Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
    {
        var handlerType = typeof(IHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));
        dynamic handler = _sp.GetRequiredService(handlerType);
        return handler.HandleAsync((dynamic)request, ct);
    }
}
```

**Registration in Program.cs**:
```csharp
services.AddScoped<IDispatcher, ServiceLocatorDispatcher>();
services.AddScoped<IHandler<RegisterUserCommand, Result<UserDto>>, RegisterUserCommandHandler>();
services.AddScoped<IHandler<LoginCommand, Result<TokenDto>>, LoginCommandHandler>();
// ... etc.
```

## Rationale

- **Zero license risk** — 50 lines, MIT by default as part of your own code
- **Full control** — can add pipeline behaviors (logging, validation) if needed later
- **Interview gold** — you can explain every line; "I implemented the Mediator pattern from scratch using the Service Locator to resolve typed handlers"
- **Same interface** — Controllers use `IDispatcher.SendAsync<T>()` exactly as they would with MediatR

## Trade-offs

- No built-in pipeline behaviors (MediatR has `IPipelineBehavior<T>`)
- Adding cross-cutting concerns (logging, validation) requires extending the dispatcher manually
- MediatR has a richer ecosystem; this is intentionally minimal

## Adding a pipeline behavior later (if needed for the interview)

```csharp
// Decorator approach — wrap the handler registration:
services.Decorate<IHandler<RegisterUserCommand, Result<UserDto>>, LoggingHandler<RegisterUserCommand, Result<UserDto>>>();
```

## Consequences

- All controllers depend on `IDispatcher` only — no coupling to specific handlers
- Each command/query handler is independently testable (just call `HandleAsync` directly)
- Adding a new use case = add Command/Query + Handler class + one DI registration line
