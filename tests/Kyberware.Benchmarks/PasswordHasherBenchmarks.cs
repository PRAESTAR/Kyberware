using BenchmarkDotNet.Attributes;
using Kyberware.Security.Passwords;

namespace Kyberware.Benchmarks;

/// <summary>
/// Argon2id master heslo (control plane MCP). Hash/verify je **zámerne pomalý** (memory-hard) —
/// benchmark potvrdzuje cenu jedného break-glass loginu (rádovo desiatky ms, nie sekundy).
/// </summary>
[MemoryDiagnoser]
public class PasswordHasherBenchmarks
{
    private readonly IPasswordHasher _hasher = new Argon2idPasswordHasher();
    private string _verifier = null!;

    [GlobalSetup]
    public void Setup() => _verifier = _hasher.Hash("master-heslo");

    [Benchmark]
    public string Hash() => _hasher.Hash("master-heslo");

    [Benchmark]
    public bool Verify() => _hasher.Verify("master-heslo", _verifier);
}
