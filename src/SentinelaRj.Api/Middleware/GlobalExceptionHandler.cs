using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;

namespace SentinelaRj.Api.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails problem;

        switch (exception)
        {
            case SqliteException or IOException:
                _logger.LogError(exception, "Erro de acesso ao banco SQLite/armazenamento em {Path}", httpContext.Request.Path);
                problem = new ProblemDetails
                {
                    Type = "https://httpstatuses.com/503",
                    Title = "Serviço de dados temporariamente indisponível",
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Detail = "Não foi possível consultar a base estatística do ISP-RJ no momento. Este erro não significa ausência de ocorrências.",
                    Instance = httpContext.Request.Path
                };
                problem.Extensions["code"] = "SERVICO_DADOS_INDISPONIVEL";
                break;

            case BadHttpRequestException or JsonException:
                _logger.LogWarning("Requisição malformada em {Path}: {Message}", httpContext.Request.Path, exception.Message);
                problem = new ProblemDetails
                {
                    Type = "https://httpstatuses.com/400",
                    Title = "Requisição inválida",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "O corpo JSON ou os parâmetros da requisição são inválidos. Verifique o contrato em /swagger.",
                    Instance = httpContext.Request.Path
                };
                problem.Extensions["code"] = "REQUISICAO_INVALIDA";
                break;

            default:
                _logger.LogError(exception, "Erro inesperado em {Path}", httpContext.Request.Path);
                problem = new ProblemDetails
                {
                    Type = "https://httpstatuses.com/500",
                    Title = "Erro interno no servidor",
                    Status = StatusCodes.Status500InternalServerError,
                    Detail = "Ocorreu um erro inesperado ao processar sua solicitação. Tente novamente em instantes.",
                    Instance = httpContext.Request.Path
                };
                problem.Extensions["code"] = "ERRO_INTERNO";
                break;
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/problem+json; charset=utf-8";

        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
