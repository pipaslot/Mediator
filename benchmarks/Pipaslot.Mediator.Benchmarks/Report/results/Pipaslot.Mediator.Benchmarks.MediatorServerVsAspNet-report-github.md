```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method     | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------- |---------:|---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Middleware | 23.24 μs | 2.064 μs | 5.955 μs | 25.02 μs |  1.21 |    0.92 | 0.7324 |   9.78 KB |        1.00 |
| MinimalApi | 34.79 μs | 0.693 μs | 1.079 μs | 35.15 μs |  1.81 |    1.25 | 0.8545 |  10.42 KB |        1.06 |
| Controller | 38.74 μs | 0.729 μs | 1.045 μs | 38.74 μs |  2.01 |    1.40 | 0.9766 |  12.27 KB |        1.25 |
| Mediator   | 44.25 μs | 0.840 μs | 0.967 μs | 44.08 μs |  2.30 |    1.59 | 0.9766 |   13.4 KB |        1.37 |
