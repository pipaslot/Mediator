```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method     | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| HttpClient | 39.97 μs | 0.758 μs | 0.745 μs |  1.00 |    0.03 | 0.7324 |  11.69 KB |        1.00 |
| Mediator   | 56.05 μs | 0.930 μs | 1.273 μs |  1.40 |    0.04 | 1.9531 |  22.43 KB |        1.92 |
