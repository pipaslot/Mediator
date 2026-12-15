```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method     | Mean     | Error    | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------- |---------:|---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Middleware | 42.53 μs | 2.032 μs |  5.927 μs | 42.24 μs |  1.02 |    0.20 | 0.7324 |   9.78 KB |        1.00 |
| MinimalApi | 29.54 μs | 5.528 μs | 16.300 μs | 33.45 μs |  0.71 |    0.40 | 0.7324 |  10.36 KB |        1.06 |
| Controller | 48.57 μs | 2.320 μs |  6.839 μs | 48.70 μs |  1.16 |    0.23 | 0.9766 |  12.21 KB |        1.25 |
| Mediator   | 51.14 μs | 7.061 μs | 20.710 μs | 39.43 μs |  1.23 |    0.53 | 1.9531 |  23.55 KB |        2.41 |
