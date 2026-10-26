using FluentValidation;
using LmsPlatform.Application.Common.Exceptions;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LmsPlatform.API.Filters;

public class ValidationFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _sp;

    public ValidationFilter(IServiceProvider sp) => _sp = sp;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var errors = new Dictionary<string, List<string>>();

        foreach (var arg in context.ActionArguments.Values)
        {
            if (arg is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(arg.GetType());
            if (_sp.GetService(validatorType) is not IValidator validator) continue;

            var result = await validator.ValidateAsync(new ValidationContext<object>(arg));
            foreach (var e in result.Errors)
            {
                var field = ToCamel(e.PropertyName);
                if (!errors.TryGetValue(field, out var list))
                    errors[field] = list = new List<string>();
                list.Add(e.ErrorMessage);
            }
        }

        if (errors.Count > 0)
            throw new ValidationFailedException(
                errors.ToDictionary(k => k.Key, v => v.Value.ToArray()));

        await next();
    }

    private static string ToCamel(string name)
        => string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name[1..];
}