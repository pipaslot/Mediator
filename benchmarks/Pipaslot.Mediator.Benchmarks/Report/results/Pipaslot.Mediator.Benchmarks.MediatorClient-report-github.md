```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method        | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------- |-----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| RawHttpClient |   899.5 ns | 14.17 ns | 14.55 ns |  1.00 |    0.02 | 0.1736 |   2.15 KB |        1.00 |
| Mediator      | 7,262.3 ns | 53.23 ns | 41.56 ns |  8.08 |    0.13 | 0.7629 |   9.46 KB |        4.41 |
