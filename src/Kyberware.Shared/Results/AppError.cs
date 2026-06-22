namespace Kyberware.Shared.Results;

/// <summary>
/// Štandardizovaná chyba aplikácie použitá v <see cref="Result"/> / <c>Result&lt;T&gt;</c> a v API odpovediach.
/// </summary>
public sealed record AppError(string Code, string Message, AppErrorKind Kind = AppErrorKind.Failure)
{
    public static AppError NotFound(string message, string code = "not_found") =>
        new(code, message, AppErrorKind.NotFound);

    public static AppError Validation(string message, string code = "validation") =>
        new(code, message, AppErrorKind.Validation);

    public static AppError Conflict(string message, string code = "conflict") =>
        new(code, message, AppErrorKind.Conflict);

    public static AppError Unexpected(string message, string code = "unexpected") =>
        new(code, message, AppErrorKind.Unexpected);
}

public enum AppErrorKind
{
    Failure,
    NotFound,
    Validation,
    Conflict,
    Unauthorized,
    Forbidden,
    Unexpected,
}
