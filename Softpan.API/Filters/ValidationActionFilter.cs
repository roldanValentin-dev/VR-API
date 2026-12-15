using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Softpan.API.Filters;

public class ValidationActionFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var parameter in context.ActionDescriptor.Parameters)
        {
            var parameterName = parameter.Name;

            if (!context.ActionArguments.TryGetValue(parameterName, out var argument) || argument == null)
                continue;

            var argumentType = argument.GetType();

            // Fix: usar RequestServices (scope del request), no el IServiceProvider root.
            // Los validadores Scoped no se resuelven desde el root provider.
            var validatorType = typeof(IValidator<>).MakeGenericType(argumentType);
            var validator = context.HttpContext.RequestServices.GetService(validatorType) as IValidator;

            if (validator != null)
            {
                var validationContext = new ValidationContext<object>(argument);
                var validationResult = await validator.ValidateAsync(validationContext);

                if (!validationResult.IsValid)
                {
                    var errors = validationResult.Errors.Select(e => new
                    {
                        property = e.PropertyName,
                        message = e.ErrorMessage
                    });

                    context.Result = new BadRequestObjectResult(new
                    {
                        status = 400,
                        message = "Errores de validación",
                        errors
                    });
                    return;
                }
            }
        }

        await next();
    }
}