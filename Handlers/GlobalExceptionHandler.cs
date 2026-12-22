using Microsoft.AspNetCore.Diagnostics;
using SmartCare.API.Data;
using SmartCare.API.Exceptions;

namespace SmartCare.API.Handlers;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is AppException app)
        {
            _logger.LogInformation("Requête refusée ({Code}) : {Message}", app.Code, app.Message);
            await WriteAsync(httpContext, app.Status, app.Code, TitleFor(app.Status), app.Message, cancellationToken);
            return true;
        }

        if (exception is DbUpdateException dbUpdate && DbErrors.IsUniqueViolation(dbUpdate))
        {
            _logger.LogInformation("Conflit d'unicité lors de l'enregistrement.");
            await WriteAsync(
                httpContext,
                StatusCodes.Status409Conflict,
                ErrorCodes.SlotTaken,
                "Conflit",
                "Cette opération entre en conflit avec une donnée déjà enregistrée.",
                cancellationToken);
            return true;
        }

        _logger.LogError(exception, "Erreur non gérée.");
        await WriteAsync(
            httpContext,
            StatusCodes.Status500InternalServerError,
            ErrorCodes.Server,
            "Erreur interne",
            "Une erreur interne s'est produite.",
            cancellationToken);
        return true;
    }

    private static async Task WriteAsync(HttpContext httpContext, int status, string code, string title, string detail, CancellationToken cancellationToken)
    {
        httpContext.Response.StatusCode = status;
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = $"https://httpstatuses.io/{status}"
        };
        problem.Extensions["code"] = code;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
    }

    private static string TitleFor(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "Données invalides",
        StatusCodes.Status401Unauthorized => "Non authentifié",
        StatusCodes.Status403Forbidden => "Accès refusé",
        StatusCodes.Status404NotFound => "Introuvable",
        StatusCodes.Status409Conflict => "Conflit",
        _ => "Erreur"
    };

}
