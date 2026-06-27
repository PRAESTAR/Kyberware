using System.Reflection;
using BenchmarkDotNet.Running;

// Spustenie: dotnet run -c Release --project tests/Kyberware.Benchmarks
// (voliteľne `--filter *Mcp*` na výber konkrétnej skupiny).
_ = BenchmarkSwitcher.FromAssembly(Assembly.GetExecutingAssembly()).Run(args);
