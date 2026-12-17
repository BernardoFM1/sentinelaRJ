using SentinelaRj.Domain.Common;

namespace SentinelaRj.Api.Endpoints;

internal static class ResultExtensions
{
    public static IResult ToHttpResult<T>(this Result<T> result, HttpContext httpContext)
    {
        if (result.IsSuccess)
            return Results.Ok(result.Value);

        var error = result.Error!;
        var (statusCode, title, typeUri) = error.Type switch
        {
            DomainErrorType.Validation => (
                StatusCodes.Status400BadRequest,
                "Parâmetro ou entrada inválida",
                "https://httpstatuses.com/400"),
            DomainErrorType.NotFound => (
                StatusCodes.Status404NotFound,
                "Recurso não encontrado",
                "https://httpstatuses.com/404"),
            DomainErrorType.Conflict => (
                StatusCodes.Status409Conflict,
                "Conflito de estado",
                "https://httpstatuses.com/409"),
            DomainErrorType.ServiceUnavailable => (
                StatusCodes.Status503ServiceUnavailable,
                "Serviço temporariamente indisponível",
                "https://httpstatuses.com/503"),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Erro interno",
                "https://httpstatuses.com/500")
        };

        return Results.Problem(
            detail: error.Message,
            instance: httpContext.Request.Path,
            statusCode: statusCode,
            title: title,
            type: typeUri,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = error.Code
            });
    }
}
