using FluentValidation;
using Mediator;

namespace Harness.Application;

public sealed class ValidationBehavior<TMessage, TResponse>(IValidator<TMessage> validator)
    : IPipelineBehavior<TMessage, TResponse> where TMessage : IMessage
{
    public async ValueTask<TResponse> Handle(TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(message, cancellationToken);
        return await next(message, cancellationToken);
    }
}
