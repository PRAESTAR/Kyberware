namespace Kyberware.Shared.Results;

/// <summary>
/// Výsledok operácie bez návratovej hodnoty.
/// </summary>
public readonly record struct Result(bool IsSuccess, AppError? Error)
{
    public bool IsFailure => !IsSuccess;

    public static Result Success() => new(true, null);

    public static Result Failure(AppError error) => new(false, error);
}

/// <summary>
/// Výsledok operácie s návratovou hodnotou.
/// </summary>
public readonly record struct Result<TValue>(bool IsSuccess, TValue? Value, AppError? Error)
{
    public bool IsFailure => !IsSuccess;

    public static Result<TValue> Success(TValue value) => new(true, value, null);

    public static Result<TValue> Failure(AppError error) => new(false, default, error);
}
