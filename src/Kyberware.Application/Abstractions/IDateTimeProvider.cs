namespace Kyberware.Application.Abstractions;

/// <summary>
/// Abstrakcia pre prístup k aktuálnemu času (testovateľnosť).
/// </summary>
public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
}
