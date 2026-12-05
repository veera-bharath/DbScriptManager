using DbScriptManager.Domain.Constants;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Api.ExceptionHandling;

/// <summary>
/// Turns exceptions into a ResponseModel failure. Domain exceptions carry messages written for users;
/// anything else is logged with a correlation id and answered with a generic 500.
/// </summary>
public class AppExceptionHandler(ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    private const int SqlUniqueIndexViolation = 2601;
    private const int SqlUniqueConstraintViolation = 2627;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var response = ToResponse(exception) ?? LogUnexpected(exception);

        httpContext.Response.StatusCode = response.ResponseCode;
        await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);
        return true;
    }

    private static ResponseModel? ToResponse(Exception exception) => exception switch
    {
        DomainBadRequestsException badRequest => Failure(
            GeneralConstants.ResponseErrorCode.BadRequest, badRequest.Message, badRequest.Errors),
        DomainNotFoundException => Failure(GeneralConstants.ResponseErrorCode.NotFound, exception.Message),
        DomainUnauthorizedException => Failure(GeneralConstants.ResponseErrorCode.Unauthorized, exception.Message),
        DomainForbiddenException => Failure(GeneralConstants.ResponseErrorCode.Forbidden, exception.Message),
        DomainConflictException => Failure(GeneralConstants.ResponseErrorCode.Conflict, exception.Message),
        DbUpdateConcurrencyException => Failure(GeneralConstants.ResponseErrorCode.Conflict, GeneralConstants.ConcurrencyConflict),
        DbUpdateException { InnerException: SqlException { Number: SqlUniqueIndexViolation or SqlUniqueConstraintViolation } }
            => Failure(GeneralConstants.ResponseErrorCode.Conflict, GeneralConstants.DuplicateName),
        _ => null
    };

    private ResponseModel LogUnexpected(Exception exception)
    {
        var correlationId = Guid.NewGuid().ToString();
        logger.LogError(exception, "Unhandled exception. CorrelationId = {CorrelationId}", correlationId);
        return ResponseModel.FailureResponse(
            (int)GeneralConstants.ResponseErrorCode.SomethingWentWrong, GeneralConstants.SomethingWentWrong, correlationId);
    }

    private static ResponseModel Failure(
        GeneralConstants.ResponseErrorCode code, string message, IReadOnlyDictionary<string, string[]>? errors = null) =>
        ResponseModel.FailureResponse((int)code, message, errors: errors);
}
