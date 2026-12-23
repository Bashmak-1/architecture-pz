using FluentValidation;

namespace ArchPZ.WebApi.Validation;

/// <summary>
/// Endpoint filter: перед викликом use-case автоматично перевіряє аргумент типу T валідатором IValidator{T}.
/// Помилки повертаються структурованою відповіддю 400 ValidationProblem (RFC 7807), use-case при цьому не запускається.
/// (FluentValidation.AspNetCore для автовалідації застарів, тому фільтр власний.)
/// </summary>
public sealed class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var argument = context.Arguments.OfType<T>().FirstOrDefault();
        if (argument is null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { [typeof(T).Name] = ["Тіло запиту відсутнє"] });

        var result = await validator.ValidateAsync(argument, context.HttpContext.RequestAborted);
        return result.IsValid ? await next(context) : Results.ValidationProblem(result.ToDictionary());
    }
}
