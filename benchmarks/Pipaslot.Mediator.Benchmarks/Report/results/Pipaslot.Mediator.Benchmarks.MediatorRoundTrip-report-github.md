```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method     | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------- |---------:|---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| HttpClient | 40.86 μs | 0.808 μs | 1.477 μs | 40.59 μs |  1.00 |    0.05 | 0.7324 |  11.69 KB |        1.00 |
| Mediator   | 44.95 μs | 1.508 μs | 4.252 μs | 43.01 μs |  1.10 |    0.11 | 1.4648 |  18.55 KB |        1.59 |
