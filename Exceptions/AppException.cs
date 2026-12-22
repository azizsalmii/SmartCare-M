namespace SmartCare.API.Exceptions;

public static class ErrorCodes
{
    public const string Validation = "validation";
    public const string NotFound = "not_found";
    public const string Conflict = "conflict";
    public const string Forbidden = "forbidden";
    public const string Unauthorized = "unauthorized";
    public const string SlotUnavailable = "slot_unavailable";
    public const string SlotTaken = "slot_taken";
    public const string InvalidStatus = "invalid_status";
    public const string CancellationTooLate = "cancellation_too_late";
    public const string NoShowTooEarly = "no_show_too_early";
    public const string InvalidCredentials = "invalid_credentials";
    public const string AccountInactive = "account_inactive";
    public const string EmailNotConfigured = "email_not_configured";
    public const string InvalidToken = "invalid_token";
    public const string Server = "server_error";
}

public sealed class AppException : Exception
{
    public AppException(int status, string code, string message) : base(message)
    {
        Status = status;
        Code = code;
    }

    public int Status { get; }
    public string Code { get; }

    public static AppException NotFound(string message) => new(StatusCodes.Status404NotFound, ErrorCodes.NotFound, message);
    public static AppException Conflict(string message, string code = ErrorCodes.Conflict) => new(StatusCodes.Status409Conflict, code, message);
    public static AppException Forbidden(string message = "Vous n'êtes pas autorisé à effectuer cette action.") => new(StatusCodes.Status403Forbidden, ErrorCodes.Forbidden, message);
    public static AppException Unauthorized(string message, string code = ErrorCodes.Unauthorized) => new(StatusCodes.Status401Unauthorized, code, message);
    public static AppException Validation(string message) => new(StatusCodes.Status400BadRequest, ErrorCodes.Validation, message);
}
