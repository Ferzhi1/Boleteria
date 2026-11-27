using MediatR;

namespace Application.Common.Messaging;

public interface ICommand<out TResponse> : IRequest<TResponse>
{
}

public interface ICommand : IRequest<Unit>
{
}
