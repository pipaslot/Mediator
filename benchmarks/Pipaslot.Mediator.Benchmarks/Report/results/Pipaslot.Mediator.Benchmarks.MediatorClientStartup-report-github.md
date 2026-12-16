```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method               | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|--------------------- |----------:|---------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| SingleAction         |  45.20 μs | 0.797 μs | 0.706 μs |  1.00 |    0.02 |  4.8828 | 0.7324 |  62.25 KB |        1.00 |
| Containing502Actions | 231.11 μs | 4.322 μs | 4.043 μs |  5.11 |    0.12 | 29.2969 | 5.8594 |  370.8 KB |        5.96 |
