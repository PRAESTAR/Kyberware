using Kyberware.Application.Abstractions;

namespace Kyberware.Infrastructure.Time;

/// <summary>
/// Predvolená implementácia <see cref="IDateTimeProvider"/> na báze systémového času.
/// </summary>
public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
