using Microsoft.Extensions.Options;

namespace Kyberware.Shared.Configuration;

/// <summary>
/// Validácia <see cref="KyberwareOptions"/> pri štarte aplikácie (fail-fast).
/// Ak je centrálny config štrukturálne neplatný, aplikácia sa nespustí —
/// chyba sa prejaví okamžite, nie až za behu pri prvom dotaze.
/// </summary>
public sealed class KyberwareOptionsValidator : IValidateOptions<KyberwareOptions>
{
    public ValidateOptionsResult Validate(string? name, KyberwareOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Application.Name))
        {
            errors.Add("Application:Name je povinné.");
        }

        if (string.IsNullOrWhiteSpace(options.Database.SqlServer.ConnectionString))
        {
            errors.Add("Database:SqlServer:ConnectionString je povinné.");
        }

        if (string.IsNullOrWhiteSpace(options.Database.Mongo.ConnectionString))
        {
            errors.Add("Database:Mongo:ConnectionString je povinné.");
        }

        if (string.IsNullOrWhiteSpace(options.Database.Mongo.Database))
        {
            errors.Add("Database:Mongo:Database je povinné.");
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}
