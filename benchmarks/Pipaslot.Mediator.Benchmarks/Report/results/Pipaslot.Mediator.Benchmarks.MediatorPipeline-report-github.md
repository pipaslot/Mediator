```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method                  | Mean     | Error   | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |---------:|--------:|--------:|------:|--------:|-------:|----------:|------------:|
| Request                 | 244.3 ns | 4.86 ns | 8.76 ns |  1.00 |    0.05 | 0.0949 |   1.16 KB |        1.00 |
| RequestWith3Middlewares | 321.5 ns | 4.28 ns | 3.57 ns |  1.32 |    0.05 | 0.1178 |   1.45 KB |        1.24 |
| NestedRequest           | 716.6 ns | 7.86 ns | 7.35 ns |  2.94 |    0.11 | 0.2089 |   2.57 KB |        2.21 |
