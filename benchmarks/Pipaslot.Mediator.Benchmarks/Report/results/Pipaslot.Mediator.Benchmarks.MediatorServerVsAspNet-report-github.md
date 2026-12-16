```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method     | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Middleware | 23.19 μs | 1.030 μs | 2.971 μs |  1.02 |    0.20 | 0.7324 |   9.82 KB |        1.00 |
| MinimalApi | 34.65 μs | 0.685 μs | 1.400 μs |  1.52 |    0.24 | 0.8545 |  10.43 KB |        1.06 |
| Controller | 38.32 μs | 0.763 μs | 1.414 μs |  1.68 |    0.26 | 0.9766 |  12.27 KB |        1.25 |
| Mediator   | 44.34 μs | 0.841 μs | 0.826 μs |  1.95 |    0.30 | 0.9766 |  13.39 KB |        1.36 |
