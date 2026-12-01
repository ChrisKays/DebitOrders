using System.Reflection;
using DebitOrders.src.Validation;
using Microsoft.Extensions.DependencyInjection;

namespace DebitOrders.src.Extensions
{
    public static class MediatorSetup
    {
        // sets up MediatR, our validation step and all the validators
        public static IServiceCollection AddAppMediator(this IServiceCollection services, Assembly assembly)
        {
            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssembly(assembly);
                cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
            });

            // MediatR doesn't know about our validators, so we register them ourselves
            foreach (var type in assembly.GetTypes().Where(t => !t.IsAbstract && !t.IsInterface))
            {
                foreach (var @interface in type.GetInterfaces())
                {
                    if (@interface.IsGenericType && @interface.GetGenericTypeDefinition() == typeof(IValidator<>))
                    {
                        services.AddTransient(@interface, type);
                    }
                }
            }

            return services;
        }
    }
}
