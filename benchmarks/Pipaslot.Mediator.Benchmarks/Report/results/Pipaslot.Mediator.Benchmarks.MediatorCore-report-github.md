```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method                     | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |-----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Message                    |   116.1 ns |  2.11 ns |  3.53 ns |  1.00 |    0.04 | 0.0484 |     608 B |        1.00 |
| Request                    |   165.6 ns |  3.21 ns |  3.29 ns |  1.43 |    0.05 | 0.0644 |     808 B |        1.33 |
| MessageWithContextAccessor |   186.6 ns |  3.25 ns |  2.72 ns |  1.61 |    0.05 | 0.0789 |     992 B |        1.63 |
| RequestWithContextAccessor |   239.3 ns |  3.96 ns |  3.09 ns |  2.06 |    0.07 | 0.0949 |    1192 B |        1.96 |
| RequestWithAuthentication  |   645.3 ns | 12.63 ns | 11.81 ns |  5.57 |    0.19 | 0.2422 |    3048 B |        5.01 |
| MessageHandled             |   135.4 ns |  2.62 ns |  2.81 ns |  1.17 |    0.04 | 0.0567 |     712 B |        1.17 |
| RequestHandled             |   155.7 ns |  2.53 ns |  2.11 ns |  1.34 |    0.04 | 0.0644 |     808 B |        1.33 |
| RequestHandledThrowing     | 4,653.5 ns | 14.95 ns | 13.25 ns | 40.13 |    1.18 | 0.1602 |    2048 B |        3.37 |
