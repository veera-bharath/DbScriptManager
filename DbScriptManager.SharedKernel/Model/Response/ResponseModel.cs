namespace DbScriptManager.SharedKernel.Model.Response;

/// <summary>Envelope around every API reply: success flag, message, and either output or an error code.</summary>
public class ResponseModel
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public int ResponseCode { get; init; }

    /// <summary>Correlation id of a logged server error, for support.</summary>
    public string? ErrorId { get; init; }

    /// <summary>Field errors for validation failures (field name → messages).</summary>
    public IReadOnlyDictionary<string, string[]>? Errors { get; init; }

    public static ResponseModel<T> SuccessResponse<T>(string message, T output) =>
        new() { Success = true, Message = message, ResponseCode = 200, Output = output };

    public static ResponseModel FailureResponse(
        int responseCode,
        string message,
        string? errorId = null,
        IReadOnlyDictionary<string, string[]>? errors = null) =>
        new() { Success = false, ResponseCode = responseCode, Message = message, ErrorId = errorId, Errors = errors };
}

/// <summary>Successful reply carrying a typed <see cref="Output"/> (typed so Swagger documents it).</summary>
public class ResponseModel<T> : ResponseModel
{
    public T? Output { get; init; }
}
