```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method        | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------- |-----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| RawHttpClient |   850.1 ns | 14.86 ns | 20.83 ns |  1.00 |    0.03 | 0.1745 |   2.15 KB |        1.00 |
| Mediator      | 3,280.4 ns | 48.94 ns | 60.11 ns |  3.86 |    0.11 | 0.4120 |   5.15 KB |        2.40 |
