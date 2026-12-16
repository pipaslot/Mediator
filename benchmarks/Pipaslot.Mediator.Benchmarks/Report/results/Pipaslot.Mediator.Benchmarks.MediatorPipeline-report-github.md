```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method                  | Mean     | Error   | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |---------:|--------:|--------:|------:|--------:|-------:|----------:|------------:|
| Request                 | 230.9 ns | 4.48 ns | 4.40 ns |  1.00 |    0.03 | 0.0949 |   1.16 KB |        1.00 |
| RequestWith3Middlewares | 321.0 ns | 5.67 ns | 5.31 ns |  1.39 |    0.03 | 0.1178 |   1.45 KB |        1.24 |
| NestedRequest           | 687.3 ns | 7.87 ns | 6.57 ns |  2.98 |    0.06 | 0.2089 |   2.57 KB |        2.21 |
