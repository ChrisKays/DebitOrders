using DebitOrders.src.Exceptions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace DebitOrders.src.Validation
{
    public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        private readonly IServiceProvider _serviceProvider;

        public ValidationBehavior(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            var validators = _serviceProvider.GetServices<IValidator<TRequest>>();
            var errors = validators.SelectMany(v => v.Validate(request)).ToList();

            if (errors.Count > 0)
            {
                throw new InstructionValidationException(errors);
            }

            return next();
        }
    }
}
