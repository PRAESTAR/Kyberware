using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;

namespace Kyberware.Security.Passwords;

/// <summary>
/// Argon2id hasher (RFC 9106) cez BouncyCastle — **pure-managed**, funguje aj na Windows Serveri 2019.
/// Verifier je v PHC formáte <c>$argon2id$v=19$m=..,t=..,p=..$saltB64$hashB64</c> (nesie aj parametre).
/// </summary>
public sealed class Argon2idPasswordHasher : IPasswordHasher
{
    private const int MemoryKb = 65536;   // 64 MB
    private const int Iterations = 3;
    private const int Parallelism = 1;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Derive(password, salt, MemoryKb, Iterations, Parallelism, HashSize);

        return $"$argon2id$v=19$m={MemoryKb},t={Iterations},p={Parallelism}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string encodedHash)
    {
        ArgumentNullException.ThrowIfNull(password);
        if (string.IsNullOrEmpty(encodedHash))
        {
            return false;
        }

        // $argon2id$v=19$m=..,t=..,p=..$<saltB64>$<hashB64>
        var parts = encodedHash.Split('$', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5 || !string.Equals(parts[0], "argon2id", StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            int memory = 0, iterations = 0, parallelism = 0;
            foreach (var pair in parts[2].Split(','))
            {
                var kv = pair.Split('=', 2);
                if (kv.Length != 2)
                {
                    return false;
                }

                var value = int.Parse(kv[1], CultureInfo.InvariantCulture);
                switch (kv[0])
                {
                    case "m": memory = value; break;
                    case "t": iterations = value; break;
                    case "p": parallelism = value; break;
                }
            }

            var salt = Convert.FromBase64String(parts[3]);
            var expected = Convert.FromBase64String(parts[4]);
            var actual = Derive(password, salt, memory, iterations, parallelism, expected.Length);

            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] Derive(string password, byte[] salt, int memoryKb, int iterations, int parallelism, int hashSize)
    {
        var parameters = new Argon2Parameters.Builder(Argon2Parameters.Argon2id)
            .WithVersion(Argon2Parameters.Version13)
            .WithSalt(salt)
            .WithMemoryAsKB(memoryKb)
            .WithIterations(iterations)
            .WithParallelism(parallelism)
            .Build();

        var generator = new Argon2BytesGenerator();
        generator.Init(parameters);

        var output = new byte[hashSize];
        generator.GenerateBytes(Encoding.UTF8.GetBytes(password), output);
        return output;
    }
}
