using Kyberware.Security.Abstractions;
using Kyberware.Security.Classical;
using Kyberware.Security.Hybrid;
using Kyberware.Security.Passwords;
using Kyberware.Security.PostQuantum;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Kyberware.Security;

/// <summary>
/// DI registrácia crypto-agilnej vrstvy (ADR-0009). Aktívny KEM / podpis sa vyberá podľa
/// <see cref="CryptoOptions"/> (default = klasické, žiadna zmena správania).
/// </summary>
public static class CryptoServiceCollectionExtensions
{
    /// <summary>
    /// Zaregistruje všetky krypto providery a vystaví <see cref="IKeyEncapsulationProvider"/>
    /// a <see cref="ISignatureProvider"/> podľa konfigurácie.
    /// </summary>
    public static IServiceCollection AddKyberwareCryptography(
        this IServiceCollection services,
        Action<CryptoOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<CryptoOptions>();
        if (configure is not null)
        {
            services.Configure(configure);
        }

        // Hashovanie hesiel (Argon2id) — napr. master heslo ovládania MCP (ADR-0014).
        services.AddSingleton<IPasswordHasher, Argon2idPasswordHasher>();

        // Bezstavové providery -> singletony.
        services.AddSingleton<RsaOaepKemProvider>();
        services.AddSingleton<MlKemKemProvider>();
        services.AddSingleton<HybridKemProvider>();
        services.AddSingleton<EcdsaSignatureProvider>();
        services.AddSingleton<MlDsaSignatureProvider>();

        services.AddSingleton<IKeyEncapsulationProvider>(static sp =>
        {
            var mode = sp.GetRequiredService<IOptions<CryptoOptions>>().Value.Kem;
            return mode switch
            {
                CryptoMode.PostQuantum => sp.GetRequiredService<MlKemKemProvider>(),
                CryptoMode.Hybrid => sp.GetRequiredService<HybridKemProvider>(),
                _ => sp.GetRequiredService<RsaOaepKemProvider>(),
            };
        });

        services.AddSingleton<ISignatureProvider>(static sp =>
        {
            var mode = sp.GetRequiredService<IOptions<CryptoOptions>>().Value.Signature;
            return mode switch
            {
                CryptoMode.PostQuantum => sp.GetRequiredService<MlDsaSignatureProvider>(),
                _ => sp.GetRequiredService<EcdsaSignatureProvider>(),
            };
        });

        return services;
    }
}
