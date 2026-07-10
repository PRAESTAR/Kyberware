namespace Kyberware.Shared.Common;

/// <summary>
/// Štandardná stránkovaná odpoveď pre kolekcie (ADR-0008: stránkovanie je povinné —
/// žiadne neohraničené zoznamy).
/// </summary>
public sealed record PagedResultDto<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);
