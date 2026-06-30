using Microsoft.Extensions.DependencyInjection;

namespace Horoscopo.Application.Dispatcher;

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
