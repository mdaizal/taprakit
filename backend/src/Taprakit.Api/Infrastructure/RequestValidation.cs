using System.Text.Json;

namespace Taprakit.Api.Infrastructure;

/// <summary>Runs the FluentValidation validator of every endpoint parameter that has one.</summary>
internal static class RequestValidation
{
    public static EndpointFilterDelegate Create(EndpointFilterFactoryContext context, EndpointFilterDelegate next)
    {
        var isService = context.ApplicationServices.GetRequiredService<IServiceProviderIsService>();
        var targets = context.MethodInfo.GetParameters()
            .Select(p => (p.Position, Validator: typeof(IValidator<>).MakeGenericType(p.ParameterType)))
            .Where(t => isService.IsService(t.Validator))
            .ToArray();

        if (targets.Length == 0)
            return next;

        return async invocation =>
        {
            var http = invocation.HttpContext;
            var errors = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            foreach (var (position, validatorType) in targets)
            {
                if (invocation.Arguments[position] is not { } model)
                    continue;

                var validator = (IValidator)http.RequestServices.GetRequiredService(validatorType);
                var result = await validator.ValidateAsync(new ValidationContext<object>(model), http.RequestAborted);
                foreach (var failure in result.Errors)
                {
                    var key = JsonName(failure.PropertyName);
                    if (!errors.TryGetValue(key, out var messages))
                        errors[key] = messages = [];
                    messages.Add(failure.ErrorMessage);
                }
            }

            return errors.Count == 0
                ? await next(invocation)
                : TypedResults.ValidationProblem(
                    errors.ToDictionary(e => e.Key, e => e.Value.ToArray()),
                    extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.ValidationFailed });
        };
    }

    // "Ids[0]" -> "ids[0]", matching the JSON the client sent.
    private static string JsonName(string path) =>
        string.Join('.', path.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
