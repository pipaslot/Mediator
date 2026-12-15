```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method                   | Mean     | Error   | StdDev   | Ratio | RatioSD | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|------------------------- |---------:|--------:|---------:|------:|--------:|---------:|---------:|---------:|----------:|------------:|
| SystemTextJsonSerializer | 357.4 μs | 6.21 μs |  5.19 μs |  1.00 |    0.02 | 124.0234 | 124.0234 | 124.0234 | 439.91 KB |        1.00 |
| MediatorSerializer       | 506.9 μs | 9.72 μs | 10.40 μs |  1.42 |    0.03 |  60.5469 |  60.5469 |  60.5469 | 467.15 KB |        1.06 |
